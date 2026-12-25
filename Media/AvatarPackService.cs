using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using WishlistBot.Model;
using WishlistBot.Model.User;
using WishlistBot.Text;

namespace WishlistBot.Media;

/// <summary>
/// Аватарки пользователей как кастомные эмодзи — ровно та же механика, что у миниатюр
/// вишей, но набор на человека отдельный и в нём всегда один стикер.
///
/// Почему отдельный набор: аватарка одна и меняется сама по себе, а миниатюры вишей
/// растут и удаляются вместе с вишами. Один стикер в наборе позволяет менять его
/// через <c>replaceStickerInSet</c>, не трогая ничего другого.
///
/// Аватарку бот не получает push-уведомлением, её надо спрашивать: раз в сутки
/// (и на старте) идём <c>getUserProfilePhotos</c> и сравниваем <c>file_unique_id</c>
/// с тем, из которого собран стикер. Если аватарки нет — ничего не рисуем.
/// </summary>
public class AvatarPackService(
    ILogger<AvatarPackService> logger, ITelegramBotClient client, Config config, TimeProvider clock,
    IDbContextFactory<UserContext> usersFactory, IDbContextFactory<MediaStorageContext> mediaFactory,
    EmojiPackState state)
{
    /// <summary>
    /// Запасной эмодзи стикера. Telegram требует хотя бы один — он же показывается
    /// в уведомлениях и при пересылке от не-Premium пользователя.
    /// </summary>
    public const string FallbackEmoji = "\U0001f464";

    /// <summary>Как часто спрашиваем Telegram про аватарку.</summary>
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromHours(24);

    /// <summary>Имя набора аватарки: <c>a&lt;id в hex&gt;_by_&lt;bot_username&gt;</c>.</summary>
    public string BuildSetName(long telegramId) =>
        $"a{telegramId:x}_by_{config.Username}";

    /// <summary>
    /// Ключ аватарки в медиа-хранилище: по нему экран профиля вставляет картинку блоком,
    /// как в окне виша. Синтетический, к Telegram file_id не привязан.
    /// </summary>
    public static string BuildMediaKey(long telegramId) => $"avatar:{telegramId}";

    /// <summary>Id стикеров-аватарок для экранов: один запрос на страницу списка.</summary>
    public Dictionary<int, string> GetEmojiIds(IEnumerable<int> userIds)
    {
        var result = new Dictionary<int, string>();

        if (!state.Enabled)
            return result;

        var ids = userIds.Distinct().ToList();

        if (ids.Count == 0)
            return result;

        using var userContext = usersFactory.CreateDbContext();

        var avatars = userContext.Avatars
            .Where(avatar => avatar.CustomEmojiId != null && ids.Contains(avatar.UserId))
            .Select(avatar => new { avatar.UserId, avatar.CustomEmojiId })
            .ToList();

        foreach (var avatar in avatars)
            result[avatar.UserId] = avatar.CustomEmojiId;

        return result;
    }

    /// <summary>Есть ли у пользователя собранная аватарка (для блока картинки в профиле).</summary>
    public bool HasAvatar(int userId)
    {
        using var userContext = usersFactory.CreateDbContext();

        return userContext.Avatars.Any(avatar => avatar.UserId == userId && avatar.CustomEmojiId != null);
    }

    /// <summary>
    /// Сверяет аватарки с Telegram: берёт пользователей, которых давно не проверяли,
    /// и обновляет стикеры. Возвращает, сколько проверили.
    /// </summary>
    public async Task<int> SyncAsync(int batchSize, CancellationToken cancellationToken = default)
    {
        if (!state.Enabled)
            return 0;

        var cutoff = clock.GetUtcNow().UtcDateTime - RefreshInterval;

        List<(int UserId, long TelegramId, string FirstName)> users;

        using (var userContext = usersFactory.CreateDbContext())
        {
            users = (await userContext.Users
                .Include(u => u.Avatar)
                .Where(u => u.Avatar == null || u.Avatar.CheckedAt == null || u.Avatar.CheckedAt < cutoff)
                .OrderBy(u => u.Avatar.CheckedAt ?? DateTime.MinValue)
                .Take(batchSize)
                .Select(u => new { u.UserId, u.TelegramId, u.FirstName })
                .ToListAsync(cancellationToken))
                .Select(u => (u.UserId, u.TelegramId, u.FirstName))
                .ToList();
        }

        foreach (var (userId, telegramId, firstName) in users)
            await SyncUserAsync(userId, telegramId, firstName, cancellationToken);

        return users.Count;
    }

    private async Task SyncUserAsync(int userId, long telegramId, string firstName, CancellationToken cancellationToken = default)
    {
        UserProfilePhotos photos;

        try
        {
            photos = await client.GetUserProfilePhotos(telegramId, limit: 1, cancellationToken: cancellationToken);
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            // Пользователь мог запретить доступ или удалить аккаунт: просто попробуем позже
            logger.LogWarning("Failed to read profile photos of [{userId}]: {error}", userId, e.Message);
            TouchCheckedAt(userId);
            return;
        }

        var photo = photos.Photos?.FirstOrDefault()?.Largest();

        if (photo is null)
        {
            // Аватарки нет — и рисовать нечего: чистим стикер и блоб
            await ClearAsync(userId, telegramId, cancellationToken);
            return;
        }

        var stored = GetStored(userId);

        if (stored?.SourceUniqueId == photo.FileUniqueId && !string.IsNullOrEmpty(stored.CustomEmojiId))
        {
            TouchCheckedAt(userId);
            return;
        }

        try
        {
            var data = await DownloadAsync(photo.FileId, cancellationToken);

            if (data is null)
            {
                TouchCheckedAt(userId);
                return;
            }

            // Блоб для блока картинки в профиле (как фото виша) — сжатый JPEG
            var blob = ImageCompressor.Compress(data);

            if (blob is null)
            {
                logger.LogWarning("Avatar of [{userId}] is not a picture, skipped", userId);
                TouchCheckedAt(userId);
                return;
            }

            // Миниатюра-эмодзи — из того же блоба (он уже перекодирован и не гигантский)
            var thumbnail = ImageCompressor.CompressEmoji(blob.Data);

            if (thumbnail is null)
            {
                logger.LogWarning("Avatar of [{userId}] is too small for a thumbnail ({width}×{height})",
                    userId, blob.Width, blob.Height);
                TouchCheckedAt(userId);
                return;
            }

            SaveBlob(telegramId, blob.Data);

            var (emojiId, stickerFileId, setName) = await UploadAsync(userId, telegramId, firstName, thumbnail, stored, cancellationToken);

            if (emojiId is null)
            {
                TouchCheckedAt(userId);
                return;
            }

            SaveAvatar(userId, setName, emojiId, stickerFileId, photo.FileUniqueId);

            logger.LogInformation("Avatar of [{userId}] is made: emoji [{emojiId}] in '{setName}'",
                userId, emojiId, setName);
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Failed to update avatar of [{userId}]: {error}", userId, e.Message);
            TouchCheckedAt(userId);
        }
    }

    /// <summary>Кладёт или заменяет единственный стикер в наборе аватарки.</summary>
    private async Task<(string EmojiId, string FileId, string SetName)> UploadAsync(
        int userId, long telegramId, string firstName, byte[] thumbnail, WishEmojiAvatarModel stored, CancellationToken cancellationToken = default)
    {
        var setName = stored?.SetName ?? BuildSetName(telegramId);

        using var stream = new MemoryStream(thumbnail);
        var uploaded = await client.UploadStickerFile(
            userId: telegramId,
            sticker: new InputFileStream(stream, "avatar.webp"),
            stickerFormat: StickerFormat.Static, cancellationToken: cancellationToken);

        var sticker = new InputSticker(
            InputFile.FromFileId(uploaded.FileId),
            StickerFormat.Static,
            [FallbackEmoji]);

        var existing = await TryGetSetAsync(setName, cancellationToken);

        if (existing is null)
        {
            await client.CreateNewStickerSet(
                userId: telegramId,
                name: setName,
                title: $"Аватарка: {firstName}",
                stickers: [sticker],
                stickerType: StickerType.CustomEmoji, cancellationToken: cancellationToken);
        }
        else
        {
            // В наборе ровно один стикер — заменяем его. Emoji id при этом меняется,
            // поэтому новый id обязательно сохраняем (проверено живой отправкой:
            // rich-probe/avatar_probe.py).
            var old = existing.Stickers.FirstOrDefault();

            if (old is null)
                await client.AddStickerToSet(telegramId, setName, sticker, cancellationToken: cancellationToken);
            else
                await client.ReplaceStickerInSet(telegramId, setName, old.FileId, sticker, cancellationToken: cancellationToken);
        }

        var set = await TryGetSetAsync(setName, cancellationToken);
        var added = set?.Stickers.FirstOrDefault(s => s.CustomEmojiId is not null);

        if (added is null)
        {
            logger.LogWarning("Telegram did not return the avatar sticker of [{userId}]", userId);
            return (null, null, setName);
        }

        return (added.CustomEmojiId, added.FileId, setName);
    }

    private async Task<byte[]> DownloadAsync(string fileId, CancellationToken cancellationToken = default)
    {
        var file = await client.GetFile(fileId, cancellationToken: cancellationToken);

        if (file.FilePath is null)
            return null;

        using var stream = new MemoryStream();
        await client.DownloadFile(file.FilePath, stream, cancellationToken: cancellationToken);

        return stream.ToArray();
    }

    /// <summary>Аватарки больше нет: убираем набор и блоб, в списках ничего не рисуем.</summary>
    private async Task ClearAsync(int userId, long telegramId, CancellationToken cancellationToken = default)
    {
        var stored = GetStored(userId);

        if (!string.IsNullOrEmpty(stored?.SetName))
        {
            try
            {
                await client.DeleteStickerSet(stored.SetName, cancellationToken: cancellationToken);
            }
            catch (Exception e) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning("Failed to delete avatar pack '{setName}': {error}", stored.SetName, e.Message);
            }
        }

        using (var userContext = usersFactory.CreateDbContext())
        {
            var avatar = userContext.Avatars.FirstOrDefault(row => row.UserId == userId);

            // Строка обязана появиться даже у того, у кого аватарки никогда не было:
            // иначе CheckedAt остаётся null и сверка возвращается к нему каждый проход
            if (avatar is null)
            {
                avatar = new WishEmojiAvatarModel() { UserId = userId };
                userContext.Avatars.Add(avatar);
            }

            avatar.SetName = null;
            avatar.CustomEmojiId = null;
            avatar.CustomEmojiFileId = null;
            avatar.SourceUniqueId = null;
            avatar.CheckedAt = clock.GetUtcNow().UtcDateTime;
            avatar.UpdatedAt = null;

            await userContext.SaveChangesAsync(cancellationToken);
        }

        using (var storageContext = mediaFactory.CreateDbContext())
        {
            var blob = storageContext.StoredMedia.FirstOrDefault(m => m.Key == BuildMediaKey(telegramId));

            if (blob is not null)
            {
                storageContext.StoredMedia.Remove(blob);
                await storageContext.SaveChangesAsync(cancellationToken);
            }
        }
    }

    private WishEmojiAvatarModel GetStored(int userId)
    {
        using var userContext = usersFactory.CreateDbContext();

        return userContext.Avatars.FirstOrDefault(avatar => avatar.UserId == userId);
    }

    private void TouchCheckedAt(int userId)
    {
        using var userContext = usersFactory.CreateDbContext();

        var avatar = userContext.Avatars.FirstOrDefault(row => row.UserId == userId);

        if (avatar is null)
        {
            avatar = new WishEmojiAvatarModel() { UserId = userId };
            userContext.Avatars.Add(avatar);
        }

        avatar.CheckedAt = clock.GetUtcNow().UtcDateTime;
        userContext.SaveChanges();
    }

    private void SaveAvatar(int userId, string setName, string emojiId, string stickerFileId, string sourceUniqueId)
    {
        using var userContext = usersFactory.CreateDbContext();

        var avatar = userContext.Avatars.FirstOrDefault(row => row.UserId == userId);

        if (avatar is null)
        {
            avatar = new WishEmojiAvatarModel() { UserId = userId };
            userContext.Avatars.Add(avatar);
        }

        avatar.SetName = setName;
        avatar.CustomEmojiId = emojiId;
        avatar.CustomEmojiFileId = stickerFileId;
        avatar.SourceUniqueId = sourceUniqueId;
        avatar.CheckedAt = clock.GetUtcNow().UtcDateTime;
        avatar.UpdatedAt = clock.GetUtcNow().UtcDateTime;

        userContext.SaveChanges();
    }

    /// <summary>Кладёт картинку аватарки в медиа-базу: профиль покажет её блоком, как фото виша.</summary>
    private void SaveBlob(long telegramId, byte[] jpeg)
    {
        var key = BuildMediaKey(telegramId);

        using var storageContext = mediaFactory.CreateDbContext();

        var item = storageContext.StoredMedia.FirstOrDefault(m => m.Key == key);

        if (item is null)
        {
            item = new MediaItemModel()
            {
                Key = key,
                CreatedAt = clock.GetUtcNow().UtcDateTime,
                SizeChecked = true
            };

            storageContext.StoredMedia.Add(item);
        }

        using var data = SkiaSharp.SKData.CreateCopy(jpeg);
        using var image = SkiaSharp.SKImage.FromEncodedData(data);

        item.Data = jpeg;
        item.Width = image?.Width ?? 0;
        item.Height = image?.Height ?? 0;
        item.SizeBytes = jpeg.Length;

        storageContext.SaveChanges();
    }

    private async Task<StickerSet> TryGetSetAsync(string setName, CancellationToken cancellationToken = default)
    {
        try
        {
            return await client.GetStickerSet(setName, cancellationToken: cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }
}
