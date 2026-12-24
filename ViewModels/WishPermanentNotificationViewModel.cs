using WishlistBot.Notification;

namespace WishlistBot.ViewModels;

internal sealed record WishPermanentNotificationViewModel(int SourceId, string FirstName, long TelegramId, string Tag, int WishId, string WishName) : NotificationViewModel;
