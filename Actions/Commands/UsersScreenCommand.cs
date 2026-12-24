using Microsoft.EntityFrameworkCore;
using WishlistBot.BotMessages;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class UsersScreenCommand
{
    internal static UsersViewModel Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var users = userContext.Users
            .Include(u => u.Wishes)
            .Include(u => u.Friends)
            .AsNoTracking()
            .ToList();

        var sender = userContext.Users
            .Include(u => u.ListPositions).ThenInclude(l => l.AdminUserPage)
            .First(u => u.UserId == userId);

        var page = TextListMessageUtils.ResolvePage(parameters, users.Count, sender.ListPositions.AdminUserPage,
            TextListMessageUtils.ItemsPerPage);
        var rows = users.Skip(page.FirstIndex).Take(page.Count)
            .Select(user => new AdminUserRow(user.FirstName, DeepLink.BuildAdminUser(user.UserId),
                user.Wishes.Count, user.Wishes.Count(wish => wish.HasVisibleClaim), user.Friends.Count)).ToList().AsReadOnly();
        return new(page, users.Count, rows) { CommonParameters = parameters.ToString() };
    }
}
