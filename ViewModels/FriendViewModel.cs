namespace WishlistBot.ViewModels;

internal sealed record FriendBirthdayView(DateOnly? BirthDate, DateOnly NextBirthday, int DaysUntil, int? NextAge);

internal sealed record FriendProfileView(string FirstName, long TelegramId, string Tag,
    bool IsSelf, bool IsFriend, int WishesCount, string MediaKey, FriendBirthdayView Birthday,
    string Notes, string SubscribeLink);

internal sealed record FriendViewModel(FriendProfileView Profile) : ViewModel;
