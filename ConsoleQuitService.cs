using Microsoft.Extensions.Hosting;

namespace WishlistBot;

internal class ConsoleQuitService(IHostApplicationLifetime lifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (Console.IsInputRedirected)
            return;

        while (!stoppingToken.IsCancellationRequested)
        {
            if (Console.KeyAvailable && Console.ReadKey(intercept: true).Key == ConsoleKey.Q)
            {
                lifetime.StopApplication();
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(50), stoppingToken);
        }
    }
}
