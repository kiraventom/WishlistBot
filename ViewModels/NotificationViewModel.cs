namespace WishlistBot.ViewModels;

internal abstract record NotificationViewModel : ViewModel
{
    internal string SettingsLink { get; init; }
}
