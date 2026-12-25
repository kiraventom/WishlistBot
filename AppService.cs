using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types.Enums;
using WishlistBot.BotMessages;
using WishlistBot.Media;

namespace WishlistBot;

internal sealed class StartupService(IServiceScopeFactory scopes) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var services = scope.ServiceProvider;
        await services.GetRequiredService<StartupPreparation>().RunAsync(cancellationToken);
        services.GetRequiredService<ITelegramBotClient>();
        await services.GetRequiredService<MediaStorage>().SeedFromUserDatabaseAsync(cancellationToken);

        var routes = services.GetRequiredService<RouteCatalog>();
        foreach (var type in routes.Actions.Values.Concat(routes.Screens))
            services.GetRequiredService(type);

        services.GetRequiredService<MessageFactory>().Cleanup(snooze: true);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

internal sealed class AppService(
    ITelegramBotClient client, UpdateDispatcher updates, ILogger<AppService> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var options = new ReceiverOptions { AllowedUpdates = [UpdateType.Message, UpdateType.CallbackQuery] };
        logger.LogInformation("Started listening");
        return client.ReceiveAsync((_, update, token) => updates.DispatchAsync(update, token),
            (_, _, _) => Task.CompletedTask, options, stoppingToken);
    }
}

internal sealed class ConsoleQuitService(IHostApplicationLifetime lifetime) : BackgroundService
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
