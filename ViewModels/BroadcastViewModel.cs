namespace WishlistBot.ViewModels;

internal sealed record BroadcastDetails(int BroadcastId, string Text, string MediaKey, DateTime? DateTimeSent,
    bool Deleted, int ReceivedUsersCount, int TotalUsersCount, int QueuedCount);

internal sealed record BroadcastViewModel(BroadcastDetails Details) : ViewModel;
