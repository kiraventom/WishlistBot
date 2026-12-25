using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace WishlistBot.Media;

internal sealed class MediaImportWorker(
    IServiceScopeFactory scopes, TimeProvider clock, ILogger<MediaImportWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using (var scope = scopes.CreateAsyncScope())
            {
                var services = scope.ServiceProvider;
                await services.GetRequiredService<MediaImportService>().DeleteLeftoverChannelMessagesAsync(stoppingToken);
            }

            while (true)
            {
                int imported;
                await using (var scope = scopes.CreateAsyncScope())
                {
                    var service = scope.ServiceProvider.GetRequiredService<MediaImportService>();
                    if (!await service.HasPendingAsync(stoppingToken))
                        break;

                    imported = await service.ImportBatchAsync(MediaImportService.BatchSize, stoppingToken);
                    await scope.ServiceProvider.GetRequiredService<EmojiPackService>().FlushAsync(stoppingToken);
                }

                var delay = imported > 0 ? TimeSpan.FromSeconds(3) : TimeSpan.FromMinutes(5);
                await Task.Delay(delay, clock, stoppingToken);
            }

            logger.LogWarning("No legacy media is left: MediaImportService can be disabled");
        }
        catch (Exception e) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogError(e, "Media import failed");
        }
    }
}

internal sealed class MediaUpgradeWorker(
    IServiceScopeFactory scopes, TimeProvider clock, ILogger<MediaUpgradeWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var firstBatch = true;
            while (true)
            {
                await using (var scope = scopes.CreateAsyncScope())
                {
                    var service = scope.ServiceProvider.GetRequiredService<MediaUpgradeService>();
                    if (!await service.HasPendingAsync(stoppingToken))
                        break;

                    var upgraded = await service.UpgradeBatchAsync(MediaUpgradeService.BatchSize, stoppingToken);
                    await scope.ServiceProvider.GetRequiredService<EmojiPackService>().FlushAsync(stoppingToken);
                    if (upgraded is null)
                    {
                        logger.LogWarning("Full picture sizes are unknown (storage channel is not configured or " +
                                          "Telegram refused the probe), previews stay until the pictures are shown");
                        return;
                    }

                    if (upgraded == 0)
                        return;
                }

                firstBatch = false;
                await Task.Delay(TimeSpan.FromSeconds(3), clock, stoppingToken);
            }

            if (firstBatch)
                logger.LogInformation("No picture previews left: MediaUpgradeService can be disabled");
            else
                logger.LogInformation("Picture previews are upgraded");
        }
        catch (Exception e) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogError(e, "Picture upgrade failed");
        }
    }
}
