using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace WishlistBot.Media;

/// <summary>
/// Фоновая часть миниатюр вишей: догружает недостающие (старые виши, картинки, добравшиеся
/// из фона, и всё, что не собралось с первого раза) и раз в сутки сверяет наборы с Telegram.
///
/// Новые фото собираются сразу после апдейта (<see cref="MediaStorage.FlushAsync"/>), фон им
/// не нужен — здесь только хвосты. Пачками и с паузой: у Telegram есть лимиты на создание
/// стикеров, а 2 CPU контейнера не любят спешки.
/// </summary>
public sealed class EmojiPackMaintenanceService(
    IServiceScopeFactory scopes, TimeProvider clock, ILogger<EmojiPackMaintenanceService> logger) : BackgroundService
{
    public const int BatchSize = 5;

    /// <summary>Предохранитель от бесконечного цикла, если Telegram начнёт отказывать на всём.</summary>
    public const int MaxBatches = 200;

    /// <summary>Сколько пользователей за один проход сверяем по аватаркам (1 запрос на человека).</summary>
    public const int AvatarBatchSize = 50;

    /// <summary>
    /// Сколько раз быстро повторить проход после старта. Нужно из-за гонки с фоновой
    /// догрузкой блобов: на старте часть картинок ещё без блобов, они не попадают в очередь.
    /// </summary>
    public const int QuickPasses = 6;

    private static readonly TimeSpan BatchDelay = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan QuickPassDelay = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Первый проход — сразу, следующие — с паузой: к этому моменту фоновая догрузка
        // успевает импортировать старые блобы, и их миниатюры уже есть из чего собрать
        for (var pass = 0; pass < QuickPasses; ++pass)
        {
            await RunPassAsync(stoppingToken, checkPacks: pass == 0, retryFailed: false);

            if (pass < QuickPasses - 1)
                await Task.Delay(QuickPassDelay, clock, stoppingToken);
        }

        while (true)
        {
            await Task.Delay(CheckInterval, clock, stoppingToken);
            await RunPassAsync(stoppingToken, checkPacks: true, retryFailed: true);
        }
    }

    private async Task RunPassAsync(CancellationToken stoppingToken, bool checkPacks, bool retryFailed)
    {
        try
        {
            // Сначала снимаем с очереди всё, что миниатюр не заслуживает (рассылки, хвосты
            // удалённых вишей): иначе догрузка стоит на первых же безхозных картинках
            await RunBatchAsync(service => service.MarkOwnerlessMediaAsync(stoppingToken));

            var batches = 0;

            while (batches++ < MaxBatches && await RunBatchAsync(service => service.BackfillAsync(BatchSize, stoppingToken)) > 0)
                await Task.Delay(BatchDelay, clock, stoppingToken);

            if (checkPacks)
            {
                await RunBatchAsync(service => service.CheckPacksAsync(retryFailed, stoppingToken));

                // Аватарки меняются без уведомления боту, поэтому их опрашиваем:
                // на старте и раз в сутки, тем же проходом, что и сверку наборов.
                // Пачками, пока есть кого проверять (устаревшие — по CheckedAt — уходят в конец)
                var avatarPasses = 0;

                while (avatarPasses++ < MaxBatches
                    && await SyncAvatarsAsync(stoppingToken) == AvatarBatchSize)
                    await Task.Delay(BatchDelay, clock, stoppingToken);
            }
        }
        catch (Exception e) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogError(e, "Emoji pack maintenance failed");
        }
    }

    private async Task RunBatchAsync(Func<EmojiPackService, Task> operation)
    {
        await using var scope = scopes.CreateAsyncScope();
        await operation(scope.ServiceProvider.GetRequiredService<EmojiPackService>());
    }

    private async Task<int> RunBatchAsync(Func<EmojiPackService, Task<int>> operation)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await operation(scope.ServiceProvider.GetRequiredService<EmojiPackService>());
    }

    private async Task<int> SyncAvatarsAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AvatarPackService>().SyncAsync(AvatarBatchSize, stoppingToken);
    }
}
