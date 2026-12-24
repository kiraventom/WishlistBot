using WishlistBot.Model.User;

namespace WishlistBot.ViewModels;

internal sealed record WishlistCleanupViewModel(string WishlistLink, string SnoozeLink, string Toast) : NotificationViewModel;
