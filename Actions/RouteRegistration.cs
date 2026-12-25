using System.Collections.Frozen;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using WishlistBot.Actions;
using WishlistBot.Actions.Commands;
using WishlistBot.BotMessages;
using WishlistBot.BotMessages.Admin.Broadcasts;
using WishlistBot.BotMessages.Notification;
using WishlistBot.Extra;
using WishlistBot.Listeners;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.Queries;
using WishlistBot.Queries.Notification;

namespace WishlistBot;

public static class RouteRegistration
{
    public static IServiceCollection AddRoutes(this IServiceCollection services, bool runWorkers = true)
    {
        var routes = new RouteCatalog();
        services.AddSingleton(routes);
        services.AddSingleton<DeepLink>();
        services.AddScoped<ActionFactory>();
        services.AddScoped<MessageFactory>();
        foreach (var action in routes.Actions.Values)
            services.AddTransient(action);
        foreach (var screen in routes.Screens)
            services.AddTransient(screen);

        services.AddTransient<IListener, AdminMessagesListener>();
        services.AddTransient<IListener, WishMessagesListener>();
        services.AddTransient<IListener, ProfileMessagesListener>();
        services.AddScoped<KeyboardCleanup>();
        services.AddSingleton<KeyboardCleanupQueue>();
        if (runWorkers)
            services.AddHostedService<KeyboardCleaner>();

        return services;
    }
}
