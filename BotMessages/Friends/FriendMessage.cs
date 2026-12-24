using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using Serilog;
using WishlistBot.Media;
using WishlistBot.Model.User;
using WishlistBot.Text;
using WishlistBot.Queries;
using WishlistBot.Queries.Friends;
using WishlistBot.QueryParameters;

namespace WishlistBot.BotMessages.Friends;

[ChildMessage(typeof(MyFriendsMessage))]
[MessageFor(typeof(FriendQuery))]
public class FriendMessage(ILogger logger) : UserBotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = FriendRenderer.Render(FriendScreenCommand.Execute(userContext, userId, parameters));
        return Task.CompletedTask;
    }
}
