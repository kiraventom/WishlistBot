using Microsoft.EntityFrameworkCore;
using WishlistBot.BotMessages;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class UserAdminScreenCommand
{
    internal static UserAdminViewModel Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var users = userContext.Users
            .Include(u => u.Wishes)
            .Include(u => u.ClaimedWishes)
            .Include(u => u.CurrentWish)
            .Include(u => u.Profile)
            .Include(u => u.Settings)
            .Include(u => u.Friends)
            .AsNoTracking();

        var (_, target) = UserBotMessage.GetSenderAndTarget(users, userId, parameters);

        var usersList = users.OrderBy(u => u.UserId).ToList();
        var totalCount = usersList.Count;
        var index = usersList.FindIndex(u => u.UserId == target.UserId);
        var prevIndex = index - 1;
        var nextIndex = index + 1;

        var previous = index > 0 ? new AdminUserNeighbour(usersList[prevIndex].UserId, prevIndex + 1) : null;
        var next = index < totalCount - 1 ? new AdminUserNeighbour(usersList[nextIndex].UserId, nextIndex + 1) : null;

        return new(target.UserId, target.TelegramId, target.FirstName, target.SubscribeId, target.Tag,
            target.IsAdmin, target.BotState, target.LastQueryId, target.LastBotMessageId, target.CurrentWish?.Name,
            target.Wishes.Count, target.Wishes.Count(wish => wish.HasVisibleClaim), target.Friends.Count,
            target.ClaimedWishes.Count, target.Settings.SendNotifications, target.Settings.ReceiveFriendWishNotifications,
            target.Settings.NewFriendNotifications, target.Profile.Birthday, target.Profile.Notes,
            target.QueryParams, target.AllowedQueries, previous, next)
        {
            CommonParameters = parameters.ToString()
        };
    }
}
