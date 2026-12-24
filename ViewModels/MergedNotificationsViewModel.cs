using WishlistBot.QueryParameters;
using WishlistBot.Notification;

namespace WishlistBot.ViewModels;

internal sealed record MergedNotificationRow(NotificationMessageType Type, string FirstName,
    long TelegramId, string Tag, string FriendLink, string WishLink, string WishName,
    string OldWishName, WishPropertyType Changes);

internal sealed record MergedNotificationsViewModel(IReadOnlyList<MergedNotificationRow> Items) : NotificationViewModel;
