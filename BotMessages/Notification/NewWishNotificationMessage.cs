using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Queries;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;

namespace WishlistBot.BotMessages.Notification;

public class NewWishNotificationMessage : BotMessage, INotificationMessage
{
    private readonly int _notificationSourceId;
    private readonly int _newWishId;

    public NewWishNotificationMessage(ILogger logger, int notificationSourceId, int newWishId) : base(logger)
    {
        _notificationSourceId = notificationSourceId;
        _newWishId = newWishId;
    }

    public NewWishNotificationMessage(ILogger logger, NotificationModel notificationModel) : base(logger)
    {
        _notificationSourceId = notificationModel.SourceId;
        _newWishId = notificationModel.SubjectId.Value;
    }

    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = NewWishNotificationRenderer.Render(
            NewWishNotificationScreenCommand.Execute(userContext, _notificationSourceId, _newWishId, userId, parameters));
        return Task.CompletedTask;
    }
}
