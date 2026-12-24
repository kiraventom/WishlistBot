using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Queries.Friends;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;

namespace WishlistBot.BotMessages.Friends;

[ChildMessage(typeof(FriendMessage))]
[MessageFor(typeof(ConfirmRemoveFriendQuery))]
public class ConfirmRemoveFriendMessage(ILogger logger) : UserBotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = FriendshipRenderer.Render(FriendshipScreenCommand.ConfirmRemove(userContext, parameters));
        return Task.CompletedTask;
    }
}
