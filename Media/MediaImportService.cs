using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WishlistBot.Model;

namespace WishlistBot.Media;

/// <summary>
/// Разовая догрузка старых картинок: скачивает из Telegram всё, что лежит в канале-хранилище
/// и ещё не стало блобом, сжимает и убирает сообщения канала. Когда импортировать нечего —
/// пишет варнинг и больше не просыпается: новые фото сжимаются сразу после апдейта
/// (<see cref="MediaStorage.FlushAsync"/>), фон им не нужен.
/// </summary>
public class MediaImportService(ILogger<MediaImportService> logger, MediaStorage storage, IDbContextFactory<MediaStorageContext> mediaFactory)
{
    public const int BatchSize = 10;

    /// <summary>Сколько раз пробуем скачать картинку, прежде чем считать file_id мёртвым.</summary>
    public const int MaxImportAttempts = 5;

    /// <summary>
    /// Убирает из старого канала сообщения, которые в прошлый раз удалить не дали:
    /// картинки уже лежат блобами, в канале остались только копии.
    /// </summary>
    public async Task<int> DeleteLeftoverChannelMessagesAsync(CancellationToken cancellationToken = default)
    {
        List<MediaItemModel> leftovers;

        using (var storageContext = mediaFactory.CreateDbContext())
        {
            leftovers = await storageContext.StoredMedia
                .Where(m => m.LegacyMessageId != null && m.Data != null)
                .ToListAsync(cancellationToken);
        }

        if (leftovers.Count == 0)
            return 0;

        var deleted = 0;

        foreach (var mediaItem in leftovers)
        {
            if (await storage.TryDeleteLegacyChannelMessageAsync(mediaItem.MediaItemId, mediaItem.LegacyMessageId.Value, cancellationToken))
                ++deleted;
        }

        if (deleted > 0)
            logger.LogInformation("Deleted {count} leftover messages from the storage channel", deleted);

        if (leftovers.Count > deleted)
        {
            logger.LogWarning("{count} imported pictures are still in the storage channel: Telegram refused to delete them. " +
                "Give the bot the 'Delete messages' admin right in the channel and restart, or delete the messages by hand",
                leftovers.Count - deleted);
        }

        return deleted;
    }

    /// <summary>Остались ли картинки, которые ещё не стали блобом.</summary>
    public async Task<bool> HasPendingAsync(CancellationToken cancellationToken = default)
    {
        using var storageContext = mediaFactory.CreateDbContext();

        return await storageContext.StoredMedia.AnyAsync(m => m.Data == null && m.TelegramFileId != null && m.ImportAttempts < MaxImportAttempts, cancellationToken);
    }

    /// <summary>Один проход импорта. Возвращает число успешно импортированных картинок.</summary>
    public async Task<int> ImportBatchAsync(int maxItems, CancellationToken cancellationToken = default)
    {
        List<MediaItemModel> pending;

        using (var storageContext = mediaFactory.CreateDbContext())
        {
            pending = await storageContext.StoredMedia
                .Where(m => m.Data == null && m.TelegramFileId != null && m.ImportAttempts < MaxImportAttempts)
                .OrderBy(m => m.MediaItemId)
                .Take(maxItems)
                .ToListAsync(cancellationToken);
        }

        var imported = 0;
        var leftInChannel = 0;

        foreach (var mediaItem in pending)
        {
            if (!await storage.ImportAsync(mediaItem, cancellationToken))
            {
                storage.CountImportFailure(mediaItem.MediaItemId);
                continue;
            }

            ++imported;

            // Картинка уже у нас — сообщение в старом канале больше не нужно
            if (mediaItem.LegacyMessageId is { } messageId
                && !await storage.TryDeleteLegacyChannelMessageAsync(mediaItem.MediaItemId, messageId, cancellationToken))
            {
                ++leftInChannel;
            }
        }

        if (leftInChannel > 0)
        {
            logger.LogWarning("{count} imported pictures are still in the storage channel: Telegram refused to delete them. " +
                "Give the bot the 'Delete messages' admin right in the channel to clean it up, or delete the messages by hand",
                leftInChannel);
        }

        return imported;
    }
}
