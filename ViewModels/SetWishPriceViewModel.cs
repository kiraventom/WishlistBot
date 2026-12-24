using WishlistBot.Model;

namespace WishlistBot.ViewModels;

public sealed record SetWishPriceViewModel(Price PriceRange) : ViewModel;
