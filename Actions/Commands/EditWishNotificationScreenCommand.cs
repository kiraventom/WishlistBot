using Microsoft.EntityFrameworkCore;
using WishlistBot.BotMessages;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class EditWishNotificationScreenCommand
{
    internal static EditWishNotificationViewModel Execute(UserContext userContext, int sourceId, int wishId, int userId, QueryParameterCollection parameters, WishPropertyType changes)
    {
        var notificationSource = userContext.Users.First(u => u.UserId == sourceId);
        var editedWish = userContext.Wishes.First(w => w.WishId == wishId);

        var sender = userContext.Users
            .Include(u => u.WishViewSettings)
            .First(u => u.UserId == userId);

        var wishViewSettings = sender.GetOrCreateViewerTarget<WishViewSettingsModel>(sourceId);

        var pageIndex = TextListMessageUtils.GetPageIndex(notificationSource.LocateWish(wishViewSettings, editedWish).Index, CompactListMessage.WishesPerPage);

        return new(notificationSource.UserId, notificationSource.FirstName, notificationSource.TelegramId, notificationSource.Tag, editedWish.WishId, editedWish.Name, pageIndex, changes) { CommonParameters = parameters.ToString(), SettingsLink = DeepLink.BuildSettings() };
    }
}
