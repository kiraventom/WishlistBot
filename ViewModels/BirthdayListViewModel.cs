namespace WishlistBot.ViewModels;

internal sealed record BirthdayListViewModel(IReadOnlyList<FriendBirthdayRow> Friends) : NotificationViewModel;
