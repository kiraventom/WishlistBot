using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using Microsoft.EntityFrameworkCore;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.Queries;
using WishlistBot.QueryParameters;
using WishlistBot.Text;

namespace WishlistBot.BotMessages.Notification;

/// <summary>Друзьям: владелец сделал виш постоянным.</summary>
public class WishPermanentNotificationMessage : BotMessage, INotificationMessage
{
    private readonly int _notificationSourceId;
    private readonly int _wishId;

    public WishPermanentNotificationMessage(ILogger logger, int notificationSourceId, int wishId) : base(logger)
    {
        _notificationSourceId = notificationSourceId;
        _wishId = wishId;
    }

    public WishPermanentNotificationMessage(ILogger logger, NotificationModel notificationModel) : base(logger)
    {
        _notificationSourceId = notificationModel.SourceId;
        _wishId = notificationModel.SubjectId.Value;
    }

    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = WishPermanentNotificationRenderer.Render(
            WishPermanentNotificationScreenCommand.Execute(userContext, _notificationSourceId, _wishId, userId, parameters));
        return Task.CompletedTask;
    }
}
