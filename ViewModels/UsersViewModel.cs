using WishlistBot.BotMessages;

namespace WishlistBot.ViewModels;

internal sealed record AdminUserRow(string FirstName, string Link, int Wishes, int Claimed, int Friends);

internal sealed record UsersViewModel(ListPage Page, int TotalCount, IReadOnlyList<AdminUserRow> Rows) : ViewModel;
