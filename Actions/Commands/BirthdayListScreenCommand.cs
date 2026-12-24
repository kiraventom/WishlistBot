using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class BirthdayListScreenCommand
{
    internal static BirthdayListViewModel Execute(IReadOnlyList<FriendBirthday> friends, QueryParameterCollection parameters) =>
        new(friends.Select(friend => FriendBirthdayRow.From(friend)).ToList().AsReadOnly())
        {
            CommonParameters = parameters.ToString(), SettingsLink = DeepLink.BuildSettings()
        };
}
