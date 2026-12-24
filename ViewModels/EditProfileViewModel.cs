using WishlistBot.Model.User;

namespace WishlistBot.ViewModels;

internal sealed record EditProfileViewModel(Birthday? Birthday, string Notes, string SubscribeLink, int CurrentYear, bool ShowHelp) : ViewModel;
