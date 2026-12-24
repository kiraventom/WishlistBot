using Microsoft.EntityFrameworkCore;
using WishlistBot.BotMessages;
using WishlistBot.Media;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class MyFriendsScreenCommand
{
    internal static MyFriendsViewModel Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var user = userContext.Users
            .Include(u => u.ListPositions).ThenInclude(l => l.FriendPage)
            .Include(u => u.Friends).ThenInclude(f => f.Friend).ThenInclude(friend => friend.Profile)
            .Include(u => u.Friends).ThenInclude(f => f.Friend).ThenInclude(friend => friend.Wishes)
            .First(u => u.UserId == userId);

        var today = DateOnly.FromDateTime(DateTime.Now);
        var friends = user.GetSortedFriends(today);
        var totalCount = friends.Count;

        var page = TextListMessageUtils.ResolvePage(parameters, totalCount, user.ListPositions.FriendPage,
            TextListMessageUtils.TableRowsPerPage);

        var rows = friends.Skip(page.FirstIndex).Take(page.Count).ToList();
        var avatarIds = rows.Count == 0 ? null : AvatarPackService.GetEmojiIds(rows.Select(friend => friend.Friend.UserId));
        var snapshots = rows.Select(friend => FriendBirthdayRow.From(friend, avatarIds.GetValueOrDefault(friend.Friend.UserId)))
            .ToList().AsReadOnly();

        return new(totalCount, page, totalCount == 0 ? user.GetSubscribeLink() : null, snapshots)
        {
            CommonParameters = parameters.ToString()
        };
    }
}
