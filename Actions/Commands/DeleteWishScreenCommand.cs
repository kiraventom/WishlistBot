using WishlistBot.Model;
using Serilog;
using WishlistBot.Queries.EditWish;
using WishlistBot.Queries;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;
using WishlistBot.ViewModels;

using WishlistBot.BotMessages;

namespace WishlistBot.Actions.Commands;

internal sealed class DeleteWishScreenCommand(ILogger logger)
{
    internal async Task<DeleteWishViewModel> Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        parameters.Peek(QueryParameterType.WishId, out var wishId);

        var user = userContext.Users
            .Include(u => u.CurrentWish)
            .Include(u => u.Wishes)
            .First(u => u.UserId == userId);

        var deletedWish = user.Wishes.FirstOrDefault(w => w.WishId == wishId);
        var deletedWishName = deletedWish?.Name;
        // Кому сообщить об удалении: только забронировавшему (у постоянного виша бронь скрыта)
        var deletedWishRecipientId = deletedWish?.ClaimNotificationRecipientId;
        if (deletedWish is null)
        {
            logger.Error("Can't delete wish {id} from user {userId}, not found", wishId, user.UserId);
            user.CurrentWish = null;
            return new DeleteWishViewModel(Deleted: false) { CommonParameters = parameters.ToString() };
        }

        RemoveWish(userContext, user, deletedWish);

        user.CurrentWish = null;

        var deleteWishNotification = new NotificationModel()
        {
            SourceId = user.UserId,
            Type = NotificationMessageType.WishDelete,
        };

        deleteWishNotification.SetExtraString(deletedWishName);

        await NotificationService.Instance.SendToClaimer(deleteWishNotification, userContext, deletedWishRecipientId);
        return new DeleteWishViewModel(Deleted: true) { CommonParameters = parameters.ToString() };
    }

    private static void RemoveWish(UserContext userContext, UserModel user, WishModel wishToDelete)
    {
        // Уведомления про этот виш больше не актуальны: выбрасываем и записи-источники,
        // и всё, что по ним уже лежит в очереди на отправку
        var notifications = userContext.Notifications
            .Where(n => n.SubjectId == wishToDelete.WishId)
            .ToList();

        foreach (var notification in notifications)
        {
            var pending = userContext.PendingNotifications
                .Where(p => p.NotificationId == notification.NotificationId)
                .ToList();

            userContext.PendingNotifications.RemoveRange(pending);
            userContext.Notifications.Remove(notification);
        }

        user.Wishes.Remove(wishToDelete);
    }
}
