using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.ViewModels;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;

namespace WishlistBot.BotMessages.Friends;

public class FailFriendLinkMessage(ILogger logger) : BotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = StaticScreenRenderer.Render(StaticScreenCommand.Execute(StaticScreenKind.FailFriendLink, parameters));
        return Task.CompletedTask;
    }
}
