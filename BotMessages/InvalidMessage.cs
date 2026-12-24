using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.Renderers;
using WishlistBot.ViewModels;

namespace WishlistBot.BotMessages;

public class InvalidMessage(ILogger logger) : BotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = StaticScreenRenderer.Render(StaticScreenCommand.Execute(StaticScreenKind.Invalid, parameters));
        return Task.CompletedTask;
    }
}
