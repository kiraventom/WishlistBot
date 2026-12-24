using WishlistBot.Notification;

namespace WishlistBot.ViewModels;

internal sealed record NewFriendNotificationViewModel(int SourceId, string FirstName, long TelegramId, string Tag, int PageIndex) : NotificationViewModel;
