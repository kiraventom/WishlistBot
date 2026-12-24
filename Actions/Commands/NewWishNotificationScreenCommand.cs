using Microsoft.EntityFrameworkCore;
using WishlistBot.BotMessages;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class NewWishNotificationScreenCommand
{
    internal static NewWishNotificationViewModel Execute(UserContext userContext, int sourceId, int wishId, int userId, QueryParameterCollection parameters)
    {
        var notificationSource = userContext.Users.Include(u => u.Wishes).First(u => u.UserId == sourceId);
        var newWish = userContext.Wishes.First(w => w.WishId == wishId);

        var sender = userContext.Users.Include(u => u.WishViewSettings).First(u => u.UserId == userId);
        var wishViewSettings = sender.GetOrCreateViewerTarget<WishViewSettingsModel>(sourceId);

        var pageIndex = TextListMessageUtils.GetPageIndex(notificationSource.LocateWish(wishViewSettings, newWish).Index, CompactListMessage.WishesPerPage);

        return new(notificationSource.UserId, notificationSource.FirstName, notificationSource.TelegramId, notificationSource.Tag, newWish.WishId, newWish.Name, pageIndex) { CommonParameters = parameters.ToString(), SettingsLink = DeepLink.BuildSettings() };
    }
}
