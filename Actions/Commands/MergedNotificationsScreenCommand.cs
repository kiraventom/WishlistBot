using Microsoft.EntityFrameworkCore;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class MergedNotificationsScreenCommand
{
    internal static MergedNotificationsViewModel Execute(UserContext context,
        IReadOnlyList<PendingNotificationModel> pending, QueryParameterCollection parameters)
    {
        var items = new List<MergedNotificationRow>();

        foreach (var item in pending)
        {
            if (Resolve(context, item) is { } resolved)
                items.Add(resolved);
        }

        return new(items.AsReadOnly()) { CommonParameters = parameters.ToString(), SettingsLink = DeepLink.BuildSettings() };
    }

    private static MergedNotificationRow Resolve(UserContext userContext, PendingNotificationModel pendingItem)
    {
        // «Добавил вас в друзья» не заводит запись-источник: автор лежит в payload
        if (pendingItem.Type == PendingNotificationType.NewFriend)
        {
            if (!int.TryParse(pendingItem.Payload, out var sourceUserId))
                return null;

            var friend = userContext.Users.FirstOrDefault(user => user.UserId == sourceUserId);

            return friend is null
                ? null
                : new MergedNotificationRow(NotificationMessageType.NewFriend, friend.FirstName, friend.TelegramId, friend.Tag, DeepLink.BuildFriend(friend.SubscribeId[..20]), null, null, null, WishPropertyType.None);
        }

        var notification = userContext.Notifications
            .Include(n => n.Source)
            .FirstOrDefault(n => n.NotificationId == pendingItem.NotificationId);

        if (notification?.Source is not { } source)
            return null;

        var wish = notification.SubjectId is { } wishId
            ? userContext.Wishes.FirstOrDefault(w => w.WishId == wishId)
            : null;

        // От виша зависит всё, кроме «удалил»: остальные пункты ведут на виш,
        // а если виша уже нет — пункту нечего показать
        var needsWish = notification.Type is NotificationMessageType.NewWish
            or NotificationMessageType.WishEdit
            or NotificationMessageType.WishPermanent;

        if (needsWish && wish is null)
            return null;

        var oldWishName = notification.GetExtraString();

        if (notification.Type == NotificationMessageType.WishDelete && string.IsNullOrEmpty(oldWishName))
            return null;

        return new MergedNotificationRow(notification.Type, source.FirstName, source.TelegramId, source.Tag, DeepLink.BuildFriend(source.SubscribeId[..20]),
            wish is null ? null : DeepLink.BuildWish(source.SubscribeId[..20], wish.WishId), wish?.Name, oldWishName, (WishPropertyType)notification.GetExtraInt());
    }
}
