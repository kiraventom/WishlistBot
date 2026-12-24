using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Queries.Friends;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;

namespace WishlistBot.BotMessages.Friends;

[MessageFor(typeof(RemoveFriendQuery))]
public class RemoveFriendMessage(ILogger logger) : UserBotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = FriendshipRenderer.Render(FriendshipScreenCommand.Remove(userContext, userId, parameters));
        return Task.CompletedTask;
    }
}
