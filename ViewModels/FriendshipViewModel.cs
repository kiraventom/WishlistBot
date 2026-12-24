namespace WishlistBot.ViewModels;

internal enum FriendshipAction { Add, AlreadyFriends, Missing, ConfirmRemove, Remove }

internal sealed record FriendshipViewModel(FriendshipAction Action, int TargetId = 0,
    string FirstName = null, long TelegramId = 0, string Tag = null) : ViewModel;
