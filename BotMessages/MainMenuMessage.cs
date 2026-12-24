using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Model.User;
using WishlistBot.Queries;
using WishlistBot.QueryParameters;
using WishlistBot.Renderers;

namespace WishlistBot.BotMessages;

[AllowedTypes(QueryParameterType.SetSettingsTo)]
[MessageFor(typeof(MainMenuQuery))]
public class MainMenuMessage(ILogger logger) : BotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = MainMenuRenderer.Render(MainMenuScreenCommand.Execute(userContext, userId, parameters));
        return Task.CompletedTask;
    }
}
