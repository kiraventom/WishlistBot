using WishlistBot.BotMessages;

namespace WishlistBot.ViewModels;

internal sealed record BroadcastListRow(string ShortText, string Link, bool WasSent, bool Deleted);

internal sealed record BroadcastsViewModel(ListPage Page, int TotalCount, int SentCount, IReadOnlyList<BroadcastListRow> Rows) : ViewModel;
