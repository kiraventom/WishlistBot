using Microsoft.EntityFrameworkCore;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class WishlistCleanupScreenCommand
{
    internal static WishlistCleanupViewModel Execute(UserContext userContext, int userId, QueryParameterCollection parameters, bool snooze)
    {
        // Напоминание пришло по нажатию «Напомнить завтра»: откладываем его на завтра
        // и больше кнопку не показываем — вместо отдельного экрана короткий тост.
        string toast = null;
        if (snooze)
        {
            WishlistCleanupNotificationService.Snooze(userContext, userId, DateOnly.FromDateTime(DateTime.Now));
            toast = $"Напоминание придет завтра в {WishlistCleanupSchedule.RunTime:hh\\:mm}";
        }

        var user = userContext.Users.AsNoTracking().First(u => u.UserId == userId);

        // Все действия — обычные инлайн-ссылки: «Взглянете» ведёт на свой вишлист,
        // «напомнить завтра» — диплинк, который откладывает напоминание
        var wishlistLink = DeepLink.BuildWishlist(user.SubscribeId[..20]);

        var snoozeLink = WishlistCleanupNotificationService.IsSnoozed(userContext, userId)
            ? null
            : DeepLink.BuildCleanupSnooze();

        return new(wishlistLink, snoozeLink, toast) { CommonParameters = parameters.ToString(), SettingsLink = DeepLink.BuildSettings() };
    }
}
