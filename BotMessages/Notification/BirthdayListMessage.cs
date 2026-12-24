using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Notification;
using WishlistBot.BotMessages.Friends;
using WishlistBot.Model.User;
using WishlistBot.Queries;
using WishlistBot.Queries.Friends;
using WishlistBot.QueryParameters;

namespace WishlistBot.BotMessages.Notification;

/// <summary>
/// Дайджест дней рождения друзей — приходит 1 и 15 числа, одной таблицей.
/// </summary>
public class BirthdayListMessage(ILogger logger, IReadOnlyList<FriendBirthday> friends) : BotMessage(logger), INotificationMessage
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = BirthdayListRenderer.Render(BirthdayListScreenCommand.Execute(friends, parameters));
        return Task.CompletedTask;
    }
}
