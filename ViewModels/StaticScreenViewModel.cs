namespace WishlistBot.ViewModels;

internal enum StaticScreenKind
{
    Invalid,
    Help,
    AdminMenu,
    FailFriendLink
}

internal sealed record StaticScreenViewModel(StaticScreenKind Kind) : ViewModel;
