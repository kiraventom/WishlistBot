using WishlistBot.BotMessages;
using WishlistBot.Model.User;

namespace WishlistBot.ViewModels;

internal sealed record ClaimRow(string OwnerName, long TelegramId, string Tag, string AvatarEmojiId,
    string WishName, string WishLink, Birthday? Birthday);

internal sealed record MyClaimsViewModel(ListPage Page, int TotalCount, DateOnly Today, IReadOnlyList<ClaimRow> Rows) : ViewModel;
