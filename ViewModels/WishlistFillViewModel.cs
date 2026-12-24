using WishlistBot.Notification;

namespace WishlistBot.ViewModels;

internal sealed record WishlistFillViewModel(WishlistHolidayKind Kind, string WishlistLink) : NotificationViewModel;
