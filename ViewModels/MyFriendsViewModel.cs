using WishlistBot.BotMessages;

namespace WishlistBot.ViewModels;

internal sealed record MyFriendsViewModel(int TotalCount, ListPage Page,
    string SubscribeLink, IReadOnlyList<FriendBirthdayRow> Friends) : ViewModel;
