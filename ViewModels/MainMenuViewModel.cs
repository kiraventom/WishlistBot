using WishlistBot.QueryParameters;

namespace WishlistBot.ViewModels;

internal sealed record MainMenuViewModel(
    int UserId, string FirstName, long TelegramId, string Tag, string SubscribeLink,
    int WishesCount, int ClaimsCount, int FriendsCount, bool MissingBirthday, SettingsEnum Settings) : ViewModel;
