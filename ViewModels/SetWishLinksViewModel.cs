namespace WishlistBot.ViewModels;

public sealed record SetWishLinksViewModel(IReadOnlyList<string> Links) : ViewModel;
