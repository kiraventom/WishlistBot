using Microsoft.EntityFrameworkCore;
using WishlistBot.BotMessages;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class DeleteWishNotificationScreenCommand
{
    internal static DeleteWishNotificationViewModel Execute(UserContext userContext, int sourceId, string oldWishName, QueryParameterCollection parameters)
    {
        var notificationSource = userContext.Users.First(u => u.UserId == sourceId);

        return new(notificationSource.UserId, notificationSource.FirstName, notificationSource.TelegramId, notificationSource.Tag, oldWishName) { CommonParameters = parameters.ToString(), SettingsLink = DeepLink.BuildSettings() };
    }
}
