using WishlistBot.Model.User;
using WishlistBot.BotMessages;
using WishlistBot.Model;

namespace WishlistBot.ViewModels;

public sealed record CompactListViewModel(
    bool IsReadOnly,
    bool ReturnToFriends,
    CompactListMention Owner,
    int TotalCount,
    int FilteredCount,
    ListPage Page,
    bool ShowFilter,
    bool OnlyUnclaimed,
    SortProperty SortProperty,
    bool Descending,
    IReadOnlyList<CompactWishRow> Rows) : ViewModel;

public sealed record CompactWishRow(
    string Name,
    string DeepLink,
    Price PriceRange,
    bool IsPermanent,
    bool HasDescription,
    string FirstLink,
    bool HasMedia,
    string EmojiId,
    CompactListMention Claimer);

public sealed record CompactListMention(string Name, string Tag, long TelegramId);
