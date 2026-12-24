using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Media;
using WishlistBot.Queries;
using WishlistBot.Queries.Friends;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using WishlistBot.Text;
using Microsoft.EntityFrameworkCore;

namespace WishlistBot.BotMessages.Friends;

[AllowedListPositions(ListPosition.Friend)]
[AllowedTypes(QueryParameterType.SetListPageTo)]
[MessageFor(typeof(MyFriendsQuery))]
public class MyFriendsMessage(ILogger logger) : UserBotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = MyFriendsRenderer.Render(MyFriendsScreenCommand.Execute(userContext, userId, parameters));
        return Task.CompletedTask;
    }
}
