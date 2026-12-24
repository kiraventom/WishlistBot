using WishlistBot.QueryParameters;
using WishlistBot.Notification;

namespace WishlistBot.ViewModels;

internal sealed record EditWishNotificationViewModel(int SourceId, string FirstName, long TelegramId, string Tag, int WishId, string WishName, int PageIndex, WishPropertyType Changes) : NotificationViewModel;
