using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.Queries;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using Microsoft.EntityFrameworkCore;

namespace WishlistBot.BotMessages.Notification;

/// <summary>
/// Напоминание заглянуть в свой вишлист: после праздника там могли остаться
/// забронированные виши, которые друзья уже подарили.
/// </summary>
public class WishlistCleanupMessage(ILogger logger, bool snooze = false) : BotMessage(logger), INotificationMessage
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard, ToastText) = WishlistCleanupRenderer.Render(
            WishlistCleanupScreenCommand.Execute(userContext, userId, parameters, snooze));
        return Task.CompletedTask;
    }
}
