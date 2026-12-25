using Serilog;
using WishlistBot.Queries.EditWish;
using WishlistBot.Queries;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;
using WishlistBot.ViewModels;

namespace WishlistBot.BotMessages.EditWish;

[AllowedTypes(QueryParameterType.WishId)]
[ChildMessage(typeof(ConfirmDeleteWishMessage))]
[MessageFor(typeof(DeleteWishQuery))]
public class DeleteWishMessage(ILogger logger, NotificationService notifications) : ViewModelMessage<DeleteWishViewModel>(logger)
{
    protected override async Task<DeleteWishViewModel> Collect(UserContext userContext, int userId, QueryParameterCollection parameters)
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
            Logger.Error("Can't delete wish {id} from user {userId}, not found", wishId, user.UserId);
            user.CurrentWish = null;
            return new DeleteWishViewModel(Deleted: false);
        }

        DeleteWish(userContext, user, deletedWish);

        user.CurrentWish = null;

        var deleteWishNotification = new NotificationModel()
        {
            SourceId = user.UserId,
            Type = NotificationMessageType.WishDelete,
        };

        deleteWishNotification.SetExtraString(deletedWishName);

        await notifications.SendToClaimer(deleteWishNotification, userContext, deletedWishRecipientId);
        return new DeleteWishViewModel(Deleted: true);
    }

    protected override void Render(DeleteWishViewModel viewModel)
    {
        Keyboard.AddButton<CompactListQuery>("Назад к моим вишам");
        if (viewModel.Deleted)
            Text.Italic("Виш удалён!");
    }
}
