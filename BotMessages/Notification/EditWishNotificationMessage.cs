using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Notification;
using WishlistBot.Queries;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;

namespace WishlistBot.BotMessages.Notification;

public class EditWishNotificationMessage : BotMessage, INotificationMessage
{
    private readonly int _notificationSourceId;
    private readonly int _editedWishId;

    private readonly WishPropertyType _wishPropertyType;

    public EditWishNotificationMessage(ILogger logger, int notificationSourceId, int editedWishId, WishPropertyType wishPropertyType) : base(logger)
    {
        _notificationSourceId = notificationSourceId;
        _editedWishId = editedWishId;
        _wishPropertyType = wishPropertyType;
    }

    public EditWishNotificationMessage(ILogger logger, NotificationModel notificationModel) : base(logger)
    {
        _notificationSourceId = notificationModel.SourceId;
        _editedWishId = notificationModel.SubjectId.Value;
        _wishPropertyType = (WishPropertyType)notificationModel.GetExtraInt();
    }

    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = EditWishNotificationRenderer.Render(
            EditWishNotificationScreenCommand.Execute(userContext, _notificationSourceId, _editedWishId, userId, parameters, _wishPropertyType));
        return Task.CompletedTask;
    }
}
