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
/// Напоминание подготовить вишлист к празднику: приходит за 30 дней
/// до Нового года или личного дня рождения.
/// </summary>
public class WishlistFillMessage(ILogger logger, WishlistHolidayKind kind) : BotMessage(logger), INotificationMessage
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = WishlistFillRenderer.Render(
            WishlistFillScreenCommand.Execute(userContext, userId, kind, parameters));
        return Task.CompletedTask;
    }
}
