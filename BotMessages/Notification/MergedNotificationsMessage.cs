using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using Serilog;
using WishlistBot.BotMessages;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.Queries;
using WishlistBot.QueryParameters;
using WishlistBot.Text;

namespace WishlistBot.BotMessages.Notification;

/// <summary>
/// Несколько событий друзей, накопившихся за время активности, одним сообщением.
///
/// Внутри такого списка кнопку на каждый пункт не повесить, поэтому переходы — обычные
/// инлайн-ссылки: ссылкой служит название виша, а у «добавил в друзья» — имя друга.
/// </summary>
public class MergedNotificationsMessage(ILogger logger, IReadOnlyList<PendingNotificationModel> pending) : BotMessage(logger), INotificationMessage
{
    public int ItemsCount { get; private set; }

    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var screen = MergedNotificationsScreenCommand.Execute(userContext, pending, parameters);
        ItemsCount = screen.Items.Count;
        (Text, Keyboard) = MergedNotificationsRenderer.Render(screen);
        return Task.CompletedTask;
    }
}
