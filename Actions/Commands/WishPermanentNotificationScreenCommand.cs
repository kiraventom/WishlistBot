using Microsoft.EntityFrameworkCore;
using WishlistBot.BotMessages;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class WishPermanentNotificationScreenCommand
{
    internal static WishPermanentNotificationViewModel Execute(UserContext userContext, int sourceId, int wishId, int userId, QueryParameterCollection parameters)
    {
        var notificationSource = userContext.Users.First(u => u.UserId == sourceId);
        var wish = userContext.Wishes.First(w => w.WishId == wishId);

        return new(notificationSource.UserId, notificationSource.FirstName, notificationSource.TelegramId, notificationSource.Tag, wish.WishId, wish.Name) { CommonParameters = parameters.ToString(), SettingsLink = DeepLink.BuildSettings() };
    }
}
