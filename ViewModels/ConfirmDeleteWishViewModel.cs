namespace WishlistBot.ViewModels;

internal sealed record ConfirmDeleteWishViewModel(string Name, bool HasVisibleClaim) : ViewModel;
