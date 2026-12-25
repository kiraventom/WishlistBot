using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Telegram.Bot;
using WishlistBot.BotMessages;
using WishlistBot.Media;

namespace WishlistBot;

internal class StartupService(IServiceScopeFactory scopes) : IHostedService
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
