using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using WishlistBot.Model;
using WishlistBot.Model.User;

namespace WishlistBot.Media;

/// <summary>
/// Хранилище картинок вишей и рассылок.
///
/// Файл лежит блобом в медиа-базе (сжатый JPEG), а telegram file_id — только кэш:
/// пока Telegram его принимает, картинку не перезаливаем; если перестал (файл удалён,
/// сменился токен бота) — заливаем блоб заново и обновляем кэш. Канал-хранилище больше
/// не используется: он нужен был только чтобы file_id не умирал вместе с сообщением
/// пользователя, а теперь у нас есть своя копия файла.
/// </summary>
public class MediaStorage(
    ILogger<MediaStorage> logger, ITelegramBotClient client, Config config, TimeProvider clock,
    IDbContextFactory<UserContext> usersFactory, IDbContextFactory<MediaStorageContext> mediaFactory,
    EmojiPackService emoji)
{
    /// <summary>
    /// Ключи, которые апдейт освободил (удалили виш или выбросили черновик). Проверяются
    /// после коммита: до него удалённые строки ещё видны в базе, и проверка «никто больше
    /// не ссылается» соврала бы.
    /// </summary>
    private readonly List<string> _releasedKeys = [];

    /// <summary>Только что загруженные картинки: их надо скачать и сжать сразу после коммита.</summary>
    private readonly List<string> _uploadedKeys = [];

    /// <summary>
    /// Ключи, у которых блоб — превью, а Telegram показал размер покрупнее: перекачать надо
    /// после коммита (ключ → file_id крупного размера и его размеры).
    /// </summary>
    private readonly Dictionary<string, (string FileId, int Width, int Height)> _upgradeQueue = [];

    /// <summary>
    /// Регистрирует присланное пользователем фото и возвращает ключ, который можно положить
    /// в виш/черновик/рассылку. Сам файл скачивается и сжимается сразу после коммита
    /// апдейта — см. <see cref="FlushAsync"/>.
    /// </summary>
    public Task<string> RegisterAsync(PhotoSize photo)
    {
        var fileId = photo.FileId;

        using var storageContext = mediaFactory.CreateDbContext();
        var mediaItem = storageContext.StoredMedia.FirstOrDefault(m => m.Key == fileId);

        if (mediaItem is null)
        {
            storageContext.StoredMedia.Add(new MediaItemModel()
            {
                Key = fileId,
                TelegramFileId = fileId,
                CreatedAt = clock.GetUtcNow().UtcDateTime
            });

            storageContext.SaveChanges();
            logger.LogDebug("Registered media '{key}' for import", fileId);
        }
        else if (mediaItem.TelegramFileId is null)
        {
            mediaItem.TelegramFileId = fileId;
            storageContext.SaveChanges();
        }

        if (mediaItem?.Data is null)
            MarkForImport(fileId);

        // Миниатюра для ячейки таблицы: соберём после коммита, когда у ключа точно есть хозяин
        emoji.QueueThumbnail(fileId);

        return Task.FromResult(fileId);
    }

    /// <summary>Просит сохранить блоб сразу после коммита апдейта.</summary>
    public void MarkForImport(string key)
    {
        if (!string.IsNullOrEmpty(key) && !_uploadedKeys.Contains(key))
            _uploadedKeys.Add(key);
    }

    /// <summary>Запоминает ключ, который апдейт мог освободить (см. <see cref="FlushAsync"/>).</summary>
    public void ReleaseLater(IEnumerable<string> keys)
    {
        foreach (var key in keys)
            if (!string.IsNullOrEmpty(key) && !_releasedKeys.Contains(key))
                _releasedKeys.Add(key);
    }

    /// <summary>Вызывается только после успешного коммита в этом scope.</summary>
    public Task FlushAfterCommitAsync(UserContext userContext, CancellationToken cancellationToken = default)
    {
        ReleaseLater(userContext.ReleasedMediaKeys);
        return FlushAsync(cancellationToken);
    }

    /// <summary>
    /// Доделывает то, что нельзя делать внутри транзакции апдейта: скачивает и сжимает
    /// только что загруженные картинки и убирает блобы, на которые больше никто не ссылается.
    /// </summary>
    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        foreach (var key in TakeQueued(_uploadedKeys))
        {
            var imported = await ImportByKeyAsync(key, cancellationToken);

            if (!imported)
                logger.LogWarning("Uploaded media '{key}' is stored without a blob yet, it stays a file id only", key);
        }

        foreach (var (key, fileId, width, height) in TakeQueuedUpgrades())
        {
            if (!await UpgradeAsync(key, fileId, width, height, cancellationToken))
                logger.LogWarning("Failed to upgrade media '{key}' to {width}x{height}, blob stays as is", key, width, height);
        }

        foreach (var key in TakeQueued(_releasedKeys))
            await DeleteIfUnused(key, cancellationToken);

        // Миниатюры вишей (стикеры кастомных эмодзи) — тоже только после коммита:
        // сеть внутри транзакции апдейта не трогаем
        await emoji.FlushAsync(cancellationToken);
    }

    /// <summary>
    /// id миниатюр (кастомных эмодзи) для картинок вишей — одним запросом на страницу списка.
    /// Пустой словарь, если миниатюры выключены: тогда экран придёт с маркерами 🖼️.
    /// </summary>
    public Dictionary<string, string> GetEmojiIds(IEnumerable<string> keys)
    {
        var result = new Dictionary<string, string>();

        if (!emoji.Enabled)
            return result;

        var keyList = keys.Where(key => !string.IsNullOrEmpty(key)).Distinct().ToList();

        if (keyList.Count == 0)
            return result;

        using var storageContext = mediaFactory.CreateDbContext();

        var emojiIds = storageContext.StoredMedia
            .Where(m => m.CustomEmojiId != null && keyList.Contains(m.Key))
            .Select(m => new { m.Key, m.CustomEmojiId })
            .ToList();

        foreach (var item in emojiIds)
            result[item.Key] = item.CustomEmojiId;

        return result;
    }

    private List<(string Key, string FileId, int Width, int Height)> TakeQueuedUpgrades()
    {
        lock (_upgradeQueue)
        {
            var queued = _upgradeQueue.Select(pair => (pair.Key, pair.Value.FileId, pair.Value.Width, pair.Value.Height)).ToList();
            _upgradeQueue.Clear();
            return queued;
        }
    }

    private static List<string> TakeQueued(List<string> queue)
    {
        lock (queue)
        {
            var queued = queue.Distinct().ToList();
            queue.Clear();
            return queued;
        }
    }

    /// <summary>Скачивает и сжимает одну конкретную картинку.</summary>
    private async Task<bool> ImportByKeyAsync(string key, CancellationToken cancellationToken = default)
    {
        MediaItemModel mediaItem;

        using (var storageContext = mediaFactory.CreateDbContext())
        {
            mediaItem = await storageContext.StoredMedia.FirstOrDefaultAsync(m => m.Key == key, cancellationToken);

            if (mediaItem is null || mediaItem.Data is not null)
                return true;
        }

        if (await ImportAsync(mediaItem, cancellationToken))
            return true;

        CountImportFailure(mediaItem.MediaItemId);
        return false;
    }

    /// <summary>
    /// Удаляет блоб, если на ключ больше никто не ссылается: ни виши, ни черновики,
    /// ни рассылки. Вызывается после коммита апдейта, который мог удалить последнего хозяина.
    /// </summary>
    public async Task DeleteIfUnused(string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(key))
            return;

        using (var userContext = usersFactory.CreateDbContext())
        {
            var isUsed = await userContext.Wishes.AnyAsync(w => w.MediaKey == key, cancellationToken)
                || await userContext.WishDrafts.AnyAsync(d => d.MediaKey == key, cancellationToken)
                || await userContext.Broadcasts.AnyAsync(b => b.MediaKey == key, cancellationToken);

            if (isUsed)
                return;
        }

        using var storageContext = mediaFactory.CreateDbContext();
        var mediaItem = await storageContext.StoredMedia.FirstOrDefaultAsync(m => m.Key == key, cancellationToken);

        if (mediaItem is null)
            return;

        // Стикер-миниатюра живёт в наборе пользователя и сам не исчезнет: убираем его
        // до того, как забудем file_id стикера вместе со строкой
        await emoji.DeleteStickerAsync(mediaItem, cancellationToken);

        storageContext.StoredMedia.Remove(mediaItem);
        await storageContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Dropped media '{key}': nothing references it anymore", key);
    }

    /// <summary>
    /// Просит перекачать блоб, если Telegram показал размер крупнее того, что у нас лежит.
    /// Легаси-картинки импортированы превью: старый бот хранил file_id самого маленького
    /// размера, а <c>getFile</c> по такому file_id отдаёт именно превью, хотя сам file_id
    /// в сообщении Telegram разворачивает в полную фотографию. Скачивание — после коммита
    /// (<see cref="FlushAsync"/>), внутри транзакции сеть не трогаем.
    /// </summary>
    public void RequestUpgradeIfPreview(string key, string fileId, int width, int height)
    {
        if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(fileId) || width <= 0 || height <= 0)
            return;

        using var storageContext = mediaFactory.CreateDbContext();

        var stored = storageContext.StoredMedia
            .Where(m => m.Key == key)
            .Select(m => new { m.Width, m.Height, HasData = m.Data != null })
            .FirstOrDefault();

        if (stored is null || !stored.HasData)
            return;

        if ((long)width * height <= (long)stored.Width * stored.Height)
            return;

        lock (_upgradeQueue)
            _upgradeQueue[key] = (fileId, width, height);
    }

    /// <summary>
    /// Перекачивает блоб по file_id крупного размера и кэширует этот file_id.
    /// Ставит <see cref="MediaItemModel.SizeChecked"/>: картинка уже в полном размере.
    /// </summary>
    public async Task<bool> UpgradeAsync(string key, string fileId, int width, int height, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(fileId))
            return false;

        MediaItemModel mediaItem;

        using (var storageContext = mediaFactory.CreateDbContext())
        {
            mediaItem = await storageContext.StoredMedia.FirstOrDefaultAsync(m => m.Key == key, cancellationToken);

            if (mediaItem is null)
                return false;

            // Уже не мельче — достаточно обновить кэш file_id
            if ((long)mediaItem.Width * mediaItem.Height >= (long)width * height)
            {
                mediaItem.TelegramFileId = fileId;
                mediaItem.SizeChecked = true;
                await storageContext.SaveChangesAsync(cancellationToken);
                return true;
            }
        }

        var compressed = await DownloadAndCompressAsync(fileId, key, cancellationToken);

        if (compressed is null)
            return false;

        using (var storageContext = mediaFactory.CreateDbContext())
        {
            var stored = storageContext.StoredMedia.First(m => m.MediaItemId == mediaItem.MediaItemId);
            var oldWidth = stored.Width;
            var oldHeight = stored.Height;

            stored.Data = compressed.Data;
            stored.Width = compressed.Width;
            stored.Height = compressed.Height;
            stored.SizeBytes = compressed.Data.Length;
            stored.TelegramFileId = fileId;
            stored.SizeChecked = true;
            stored.ImportAttempts = 0;

            await storageContext.SaveChangesAsync(cancellationToken);

            // Блоб стал крупнее: миниатюра из превью могла не собраться — пробуем снова
            emoji.QueueThumbnail(key);

            logger.LogInformation("Upgraded media '{key}': {oldWidth}x{oldHeight} → {width}x{height}, {size} bytes",
                key, oldWidth, oldHeight, compressed.Width, compressed.Height, compressed.Data.Length);
        }

        return true;
    }

    /// <summary>
    /// Полный размер картинки: отправляет её в канал-хранилище по file_id и читает размеры
    /// из ответа (другого способа узнать file_id крупного размера нет: <c>getFile</c>
    /// по file_id превью отдаёт именно превью). Сообщение сразу удаляется.
    /// null — канал не настроен или Telegram не дал отправить.
    /// </summary>
    public async Task<(string FileId, int Width, int Height)?> ResolveLargestSizeAsync(string fileId, CancellationToken cancellationToken = default)
    {
        // Канал может быть не настроен (в конфиге пустышка вроде -1): тогда Telegram
        // откажет в отправке, а мы вернём null и проход по блобам просто остановится
        if (string.IsNullOrEmpty(fileId))
            return null;

        try
        {
            var message = await client.SendPhoto(chatId: config.StorageChannelId, photo: InputFile.FromFileId(fileId), cancellationToken: cancellationToken);
            var largest = message.Photo?.Largest();

            try
            {
                await client.DeleteMessage(chatId: config.StorageChannelId, messageId: message.MessageId, cancellationToken: cancellationToken);
            }
            catch (Exception e) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogDebug("Failed to delete size-probe message [{messageId}]: {error}", message.MessageId, e.Message);
            }

            return largest is null ? null : (largest.FileId, largest.Width, largest.Height);
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Failed to resolve full size of media '{fileId}': {error}", fileId, e.Message);
            return null;
        }
    }

    /// <summary>Скачивает файл из Telegram и сжимает; null — не вышло (или это не картинка).</summary>
    private async Task<CompressedImage> DownloadAndCompressAsync(string fileId, string key, CancellationToken cancellationToken = default)
    {
        try
        {
            var file = await client.GetFile(fileId, cancellationToken: cancellationToken);

            if (file.FilePath is null)
            {
                logger.LogWarning("Telegram returned no path for media '{key}'", key);
                return null;
            }

            using var stream = new MemoryStream();
            await client.DownloadFile(file.FilePath, stream, cancellationToken: cancellationToken);

            var compressed = ImageCompressor.Compress(stream.ToArray());

            if (compressed is null)
                logger.LogWarning("Media '{key}' is not a picture we can re-encode, skipping", key);

            return compressed;
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Failed to import media '{key}': {error}", key, e.Message);
            return null;
        }
    }

    /// <summary>Есть ли блоб для ключа (нужно, чтобы решить, можно ли перезалить картинку).</summary>
    public bool HasData(string key)
    {
        using var storageContext = mediaFactory.CreateDbContext();

        return storageContext.StoredMedia.Any(m => m.Key == key && m.Data != null);
    }

    /// <summary>
    /// Что отправить в Telegram для этого ключа: кэш file_id, если он есть, иначе блоб.
    /// null — картинки нет (импорт не удался или ключ пустой).
    /// </summary>
    public async Task<PreparedPhoto> PrepareAsync(string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(key))
            return null;

        using var storageContext = mediaFactory.CreateDbContext();

        // Блоб намеренно не читаем: он нужен только если Telegram отвергнет file_id
        var mediaItem = await storageContext.StoredMedia
            .Where(m => m.Key == key)
            .Select(m => new { m.TelegramFileId, HasData = m.Data != null })
            .FirstOrDefaultAsync(cancellationToken);

        if (mediaItem is null)
        {
            // Легаси: ключ — это telegram file_id, записи в медиа-базе ещё нет
            return PreparedPhoto.FromFileId(key, key);
        }

        if (mediaItem.TelegramFileId is not null)
            return PreparedPhoto.FromFileId(key, mediaItem.TelegramFileId);

        if (!mediaItem.HasData)
        {
            logger.LogWarning("Media '{key}' has neither file id nor data, sending without photo", key);
            return null;
        }

        var data = await storageContext.StoredMedia.Where(m => m.Key == key)
            .Select(m => m.Data).FirstOrDefaultAsync(cancellationToken);
        return PreparedPhoto.FromData(key, data);
    }

    /// <summary>Блоб картинки — для повторной заливки, когда Telegram отверг file_id.</summary>
    public byte[] GetData(string key)
    {
        using var storageContext = mediaFactory.CreateDbContext();

        return storageContext.StoredMedia
            .Where(m => m.Key == key)
            .Select(m => m.Data)
            .FirstOrDefault();
    }

    /// <summary>Запоминает file_id, который Telegram выдал после заливки блоба.</summary>
    public async Task RememberFileIdAsync(string key, string fileId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(fileId))
            return;

        using var storageContext = mediaFactory.CreateDbContext();
        var mediaItem = await storageContext.StoredMedia.FirstOrDefaultAsync(m => m.Key == key, cancellationToken);

        if (mediaItem is null)
        {
            storageContext.StoredMedia.Add(new MediaItemModel()
            {
                Key = key,
                TelegramFileId = fileId,
                CreatedAt = clock.GetUtcNow().UtcDateTime
            });
        }
        else
        {
            mediaItem.TelegramFileId = fileId;
        }

        await storageContext.SaveChangesAsync(cancellationToken);
        logger.LogDebug("Cached file id for media '{key}'", key);

    }

    /// <summary>
    /// Скачивает картинку из Telegram, сжимает и кладёт блобом в базу.
    /// Возвращает false, если файл уже недоступен (тогда попытки считаются в <see cref="MediaItemModel.ImportAttempts"/>).
    /// </summary>
    public async Task<bool> ImportAsync(MediaItemModel mediaItem, CancellationToken cancellationToken = default)
    {
        var fileId = mediaItem.TelegramFileId ?? mediaItem.Key;

        var compressed = await DownloadAndCompressAsync(fileId, mediaItem.Key, cancellationToken);

        if (compressed is null)
            return false;

        using var storageContext = mediaFactory.CreateDbContext();
        var stored = storageContext.StoredMedia.First(m => m.MediaItemId == mediaItem.MediaItemId);

        stored.Data = compressed.Data;
        stored.Width = compressed.Width;
        stored.Height = compressed.Height;
        stored.SizeBytes = compressed.Data.Length;
        stored.TelegramFileId = fileId;
        stored.ImportAttempts = 0;

        await storageContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Imported media '{key}': {width}x{height}, {size} bytes",
            mediaItem.Key, compressed.Width, compressed.Height, compressed.Data.Length);

        // Блоб появился уже после старта (фоновая догрузка старых картинок): миниатюру можно
        // собрать — заберёт ближайший FlushAsync, а если апдейтов нет, то догрузчик
        emoji.QueueThumbnail(mediaItem.Key);

        return true;
    }

    /// <summary>Считает неудачную попытку импорта, чтобы не долбить мёртвый file_id вечно.</summary>
    public void CountImportFailure(int mediaItemId)
    {
        using var storageContext = mediaFactory.CreateDbContext();
        var stored = storageContext.StoredMedia.FirstOrDefault(m => m.MediaItemId == mediaItemId);

        if (stored is null)
            return;

        ++stored.ImportAttempts;
        storageContext.SaveChanges();
    }

    /// <summary>
    /// Пробует убрать сообщение из старого канала-хранилища: картинка уже лежит у нас блобом.
    ///
    /// Возвращает false, если Telegram удалять не дал — обычно потому, что бот не админ
    /// с правом «удалять сообщения» в канале, либо сообщению больше 48 часов. Тогда
    /// <see cref="MediaItemModel.LegacyMessageId"/> остаётся: по нему видно, что в канале
    /// всё ещё лежит копия, и её можно убрать руками.
    /// </summary>
    public async Task<bool> TryDeleteLegacyChannelMessageAsync(int mediaItemId, int messageId, CancellationToken cancellationToken = default)
    {
        try
        {
            await client.DeleteMessage(chatId: config.StorageChannelId, messageId: messageId, cancellationToken: cancellationToken);
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogDebug("Failed to delete legacy media message [{messageId}]: {error}", messageId, e.Message);
            return false;
        }

        using var storageContext = mediaFactory.CreateDbContext();
        var stored = await storageContext.StoredMedia.FirstOrDefaultAsync(m => m.MediaItemId == mediaItemId, cancellationToken);

        if (stored is null)
            return true;

        stored.LegacyMessageId = null;
        await storageContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    /// <summary>
    /// Заводит записи для картинок, на которые ссылается пользовательская база, но которых
    /// ещё нет в медиа-базе (виши, добавленные до переезда на блобы).
    /// </summary>
    public async Task<int> SeedFromUserDatabaseAsync(CancellationToken cancellationToken = default)
    {
        List<string> keys;

        using (var userContext = usersFactory.CreateDbContext())
        {
            keys = await userContext.Wishes
                .Where(w => w.MediaKey != null)
                .Select(w => w.MediaKey)
                .Concat(userContext.WishDrafts.Where(d => d.MediaKey != null).Select(d => d.MediaKey))
                .Concat(userContext.Broadcasts.Where(b => b.MediaKey != null).Select(b => b.MediaKey))
                .Distinct()
                .ToListAsync(cancellationToken);
        }

        if (keys.Count == 0)
            return 0;

        using var storageContext = mediaFactory.CreateDbContext();
        var known = await storageContext.StoredMedia.Select(m => m.Key).ToHashSetAsync(cancellationToken);
        var added = 0;

        foreach (var key in keys.Where(key => !known.Contains(key)))
        {
            storageContext.StoredMedia.Add(new MediaItemModel()
            {
                Key = key,
                TelegramFileId = key,
                CreatedAt = clock.GetUtcNow().UtcDateTime
            });

            ++added;
        }

        if (added > 0)
        {
            await storageContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Seeded {count} media items from the user database", added);
        }

        return added;
    }
}
