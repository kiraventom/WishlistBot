using WishlistBot.Model.User;

namespace WishlistBot.ViewModels;

internal sealed record FriendBirthdayRow(string FirstName, string FriendLink, string WishlistLink,
    DateOnly? NextBirthday, int? Age, int WishesCount, string AvatarEmojiId)
{
    internal static FriendBirthdayRow From(FriendBirthday friend, string avatarEmojiId = null) =>
        new(friend.Friend.FirstName, friend.Friend.BuildFriendLink(),
            friend.WishesCount == 0 ? null : friend.Friend.BuildWishlistLink(),
            friend.NextBirthday, friend.Age, friend.WishesCount, avatarEmojiId);
}
