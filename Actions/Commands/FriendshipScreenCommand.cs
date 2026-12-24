using Microsoft.EntityFrameworkCore;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class FriendshipScreenCommand
{
    internal static async Task<FriendshipViewModel> Add(UserContext context, int userId, QueryParameterCollection parameters)
    {
        var sender = context.Users.Include(u => u.Friends).First(u => u.UserId == userId);
        parameters.Peek(QueryParameterType.UserId, out var targetId);
        var target = context.Users.FirstOrDefault(u => u.UserId == targetId);

        if (target is null)
            return new(FriendshipAction.Missing) { CommonParameters = parameters.ToString() };

        var alreadyFriends = sender.IsFriendOf(target.UserId);
        if (!alreadyFriends)
            await AddFriend(context, sender, target);

        return Snapshot(alreadyFriends ? FriendshipAction.AlreadyFriends : FriendshipAction.Add, target, parameters);
    }

    internal static Task AddFriend(UserContext context, UserModel user, UserModel friend)
    {
        FriendshipManager.AddFriend(context, user, friend);
        return NotificationService.Instance.SendNewFriend(context, user, friend.UserId);
    }

    internal static FriendshipViewModel ConfirmRemove(UserContext context, QueryParameterCollection parameters)
    {
        parameters.Peek(QueryParameterType.UserId, out var targetId);
        var target = context.Users.AsNoTracking().First(u => u.UserId == targetId);
        return Snapshot(FriendshipAction.ConfirmRemove, target, parameters);
    }

    internal static FriendshipViewModel Remove(UserContext context, int userId, QueryParameterCollection parameters)
    {
        parameters.Peek(QueryParameterType.UserId, out var targetId);
        var sender = context.Users.Include(u => u.Friends).First(u => u.UserId == userId);
        var target = context.Users.First(u => u.UserId == targetId);

        FriendshipManager.RemoveFriend(context, sender, target);
        return Snapshot(FriendshipAction.Remove, target, parameters);
    }

    private static FriendshipViewModel Snapshot(FriendshipAction action, UserModel user, QueryParameterCollection parameters) =>
        new(action, user.UserId, user.FirstName, user.TelegramId, user.Tag) { CommonParameters = parameters.ToString() };
}
