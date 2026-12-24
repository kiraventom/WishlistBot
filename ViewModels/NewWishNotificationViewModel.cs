using WishlistBot.Notification;

namespace WishlistBot.ViewModels;

internal sealed record NewWishNotificationViewModel(int SourceId, string FirstName, long TelegramId, string Tag, int WishId, string WishName, int PageIndex) : NotificationViewModel;
