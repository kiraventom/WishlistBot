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

public sealed class RouteCatalog
{
    public FrozenDictionary<string, Type> Actions { get; }
    public FrozenDictionary<Type, Type> Messages { get; }
    public FrozenSet<Type> Screens { get; }

    private readonly FrozenDictionary<string, Func<IQuery>> _queries;

    public IQuery CreateQuery(string data) => _queries[data]();

    private static IQuery NewQuery<T>() where T : IQuery, new() => new T();

    public RouteCatalog()
    {
        var types = typeof(RouteCatalog).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false }).ToArray();
        var queries = types.Where(t => typeof(IQuery).IsAssignableFrom(t)).ToHashSet();
        var actions = new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            [StartCommand.CommandName] = typeof(StartCommand),
            [AdminCommand.CommandName] = typeof(AdminCommand),
        };
        var messages = new Dictionary<Type, Type>
        {
            [typeof(WishlistCleanupSnoozeQuery)] = typeof(WishlistCleanupMessage)
        };

        // Данные рассылки и уведомлений передаются только при вызове типизированных методов фабрики.
        Screens = types.Where(t => t.IsSubclassOf(typeof(BotMessage))
            && !typeof(INotificationMessage).IsAssignableFrom(t)
            && t != typeof(FinishAddBroadcastMessage)).ToFrozenSet();

        foreach (var type in types)
        {
            foreach (var attribute in type.GetCustomAttributes<MessageForAttribute>())
            {
                if (!queries.Contains(attribute.QueryType) || !Screens.Contains(type))
                    throw new InvalidOperationException($"Invalid route {attribute.QueryType} -> {type}");
                if (!messages.TryAdd(attribute.QueryType, type))
                    throw new InvalidOperationException($"Duplicate message for {attribute.QueryType}");
            }
        }

        var builders = new Dictionary<string, Func<IQuery>>(StringComparer.Ordinal);
        var build = typeof(RouteCatalog).GetMethod(nameof(NewQuery), BindingFlags.Static | BindingFlags.NonPublic);
        foreach (var query in queries)
        {
            if (!messages.ContainsKey(query))
                throw new InvalidOperationException($"Missing message for {query}");

            var action = typeof(QueryAction<>).MakeGenericType(query);
            var create = build.MakeGenericMethod(query).CreateDelegate<Func<IQuery>>();
            var name = create().Data;
            if (string.IsNullOrEmpty(name) || !actions.TryAdd(name, action))
                throw new InvalidOperationException($"Invalid or duplicate query data '{name}' for {query}");
            builders.Add(name, create);
        }

        _queries = builders.ToFrozenDictionary(StringComparer.Ordinal);
        Actions = actions.ToFrozenDictionary(StringComparer.Ordinal);
        Messages = messages.ToFrozenDictionary();
    }
}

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
