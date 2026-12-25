using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using WishlistBot.Model;

namespace WishlistBot.Media;

/// <summary>
/// Разовая починка легаси-картинок: старый бот записывал в <c>FileId</c> file_id самого
/// маленького размера фото, поэтому импортированные в базу блобы — превью (90–320 px).
/// В сообщении такой file_id разворачивается в полную фотографию, поэтому раньше это
/// не было видно, но при перезаливке блоба картинка становилась крошечной.
///
/// Проход идёт по «подозрительно маленьким» блобам, узнаёт полный размер через
/// канал-хранилище (<see cref="MediaStorage.ResolveLargestSizeAsync"/>) и перезаписывает
/// блоб сжатым JPEG покрупнее. Результат помечается <see cref="MediaItemModel.SizeChecked"/>,
/// так что каждую картинку смотрим один раз.
/// </summary>
public class MediaUpgradeService(ILogger<MediaUpgradeService> logger, MediaStorage storage, IDbContextFactory<MediaStorageContext> mediaFactory)
{
    /// <summary>Блоб мельче этого по большей стороне считаем возможным превью.</summary>
    public const int PreviewSide = 320;

    public const int BatchSize = 10;

    /// <summary>Остались ли блобы-превью, которые ещё не проверяли.</summary>
    public async Task<bool> HasPendingAsync(CancellationToken cancellationToken = default)
    {
        using var storageContext = mediaFactory.CreateDbContext();

        return await storageContext.StoredMedia.AnyAsync(IsPreviewCandidate(), cancellationToken);
    }

    /// <summary>
    /// Один проход: проверяет до <paramref name="batchSize"/> картинок.
    /// null — полный размер не удалось узнать (канал-хранилище недоступен).
    /// </summary>
    public async Task<int?> UpgradeBatchAsync(int batchSize, CancellationToken cancellationToken = default)
    {
        List<MediaItemModel> items;

        using (var storageContext = mediaFactory.CreateDbContext())
        {
            items = await storageContext.StoredMedia
                .Where(IsPreviewCandidate())
                .OrderBy(m => m.MediaItemId)
                .Take(batchSize)
                .ToListAsync(cancellationToken);
        }

        var upgraded = 0;

        foreach (var item in items)
        {
            var fileId = item.TelegramFileId ?? item.Key;
            var fullSize = await storage.ResolveLargestSizeAsync(fileId, cancellationToken);

            if (fullSize is null)
                return null;

            if ((long)fullSize.Value.Width * fullSize.Value.Height > (long)item.Width * item.Height)
            {
                if (await storage.UpgradeAsync(item.Key, fullSize.Value.FileId, fullSize.Value.Width, fullSize.Value.Height, cancellationToken))
                    ++upgraded;
            }
            else
            {
                // Картинка изначально такая и есть — больше не смотрим
                MarkSizeChecked(item.MediaItemId);
            }
        }

        return upgraded;
    }

    private static System.Linq.Expressions.Expression<Func<MediaItemModel, bool>> IsPreviewCandidate() =>
        item => item.Data != null
                && !item.SizeChecked
                && item.Width <= PreviewSide
                && item.Height <= PreviewSide;

    private void MarkSizeChecked(int mediaItemId)
    {
        using var storageContext = mediaFactory.CreateDbContext();
        var stored = storageContext.StoredMedia.FirstOrDefault(m => m.MediaItemId == mediaItemId);

        if (stored is null)
            return;

        stored.SizeChecked = true;
        storageContext.SaveChanges();

        logger.LogDebug("Media [{mediaItemId}] is not a preview, nothing to upgrade", mediaItemId);
    }
}
