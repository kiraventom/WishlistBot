using Microsoft.Extensions.DependencyInjection;
using WishlistBot.Actions.Commands;
using WishlistBot.Queries;

namespace WishlistBot.Actions;

public sealed class ActionFactory(IServiceProvider services, RouteCatalog catalog)
{
    public IEnumerable<string> Names => catalog.Actions.Keys;

    public UserAction Find(string actionText)
    {
        if (!QueryUtils.TryParseQueryStr(actionText, out var name, out _)
            || !catalog.Actions.TryGetValue(name, out var type))
            return null;

        // Команды сопоставляются целиком, параметры после '?' допустимы только у callback.
        if (typeof(Command).IsAssignableFrom(type) && name != actionText)
            return null;

        return (UserAction)services.GetRequiredService(type);
    }
}
