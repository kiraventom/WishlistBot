using WishlistBot.Model.User;
using WishlistBot.Notification;

namespace WishlistBot.Actions.Commands;

internal sealed class AddFriendCommand
{
    public Task Execute(UserContext userContext, UserModel user, UserModel friend)
    {
        FriendshipManager.AddFriend(userContext, user, friend);

        return NotificationService.Instance.SendNewFriend(userContext, user, friend.UserId);
    }
}
