namespace WishlistBot.ViewModels;

public sealed record SetWishNameViewModel(bool LimitReached, bool IsNewWish, string CurrentName) : ViewModel;
