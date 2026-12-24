using Microsoft.EntityFrameworkCore;
using WishlistBot.BotMessages;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class WishlistFillScreenCommand
{
    internal static WishlistFillViewModel Execute(UserContext userContext, int userId, WishlistHolidayKind kind, QueryParameterCollection parameters)
    {
        var user = userContext.Users.AsNoTracking().First(u => u.UserId == userId);

        return new(kind, DeepLink.BuildWishlist(user.SubscribeId[..20])) { CommonParameters = parameters.ToString(), SettingsLink = DeepLink.BuildSettings() };
    }
}
