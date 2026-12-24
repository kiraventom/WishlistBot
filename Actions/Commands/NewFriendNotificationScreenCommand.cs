using Microsoft.EntityFrameworkCore;
using WishlistBot.BotMessages;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class NewFriendNotificationScreenCommand
{
    internal static NewFriendNotificationViewModel Execute(UserContext userContext, int sourceId, int userId, QueryParameterCollection parameters)
    {
        var notificationSource = userContext.Users.First(u => u.UserId == sourceId);

        // Порядок друзей должен совпадать с экраном «Мои друзья» (ближайший ДР, число вишей,
        // имя) — иначе страница для кнопки считается по чужому порядку и ведёт не туда.
        var notificationTarget = userContext.Users
           .Include(u => u.Friends).ThenInclude(f => f.Friend).ThenInclude(friend => friend.Profile)
           .Include(u => u.Friends).ThenInclude(f => f.Friend).ThenInclude(friend => friend.Wishes)
           .First(u => u.UserId == userId);

        var today = DateOnly.FromDateTime(DateTime.Now);
        var friends = notificationTarget.GetSortedFriends(today);

        var friendIndex = friends.FindIndex(friend => friend.Friend.UserId == sourceId);
        // Список друзей — таблица, поэтому страницы по TableRowsPerPage, а не по ItemsPerPage
        var pageIndex = TextListMessageUtils.GetPageIndex(friendIndex, TextListMessageUtils.TableRowsPerPage);

        return new(notificationSource.UserId, notificationSource.FirstName, notificationSource.TelegramId, notificationSource.Tag, pageIndex) { CommonParameters = parameters.ToString(), SettingsLink = DeepLink.BuildSettings() };
    }
}
