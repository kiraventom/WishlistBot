using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace WishlistBot.Media;

internal class MediaImportWorker(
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
