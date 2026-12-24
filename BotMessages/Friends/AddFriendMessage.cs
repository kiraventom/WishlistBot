using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Queries;
using WishlistBot.Queries.Friends;
using WishlistBot.Notification;
using WishlistBot.BotMessages.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;

namespace WishlistBot.BotMessages.Friends;

/// <summary>
/// Добавление в друзья: и по кнопке «Добавить в друзья», и по диплинку
/// <c>?start=&lt;SubscribeId&gt;</c>. Дружба создаётся сразу в обе стороны.
/// </summary>
[AllowedTypes(QueryParameterType.UserId)]
[MessageFor(typeof(AddFriendQuery))]
public class AddFriendMessage(ILogger logger) : UserBotMessage(logger)
{
    protected override async Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = FriendshipRenderer.Render(await FriendshipScreenCommand.Add(userContext, userId, parameters));
    }
}
