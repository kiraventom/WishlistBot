using WishlistBot.Notification;

namespace WishlistBot.ViewModels;

internal sealed record DeleteWishNotificationViewModel(int SourceId, string FirstName, long TelegramId, string Tag, string OldWishName) : NotificationViewModel;
