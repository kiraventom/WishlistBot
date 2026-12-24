using Microsoft.EntityFrameworkCore;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class ConfirmDeleteWishScreenCommand
{
    internal static ConfirmDeleteWishViewModel Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var user = userContext.Users.Include(u => u.CurrentWish).AsNoTracking().First(u => u.UserId == userId);
        return new(user.CurrentWish.Name, user.CurrentWish.HasVisibleClaim)
        {
            CommonParameters = parameters.ToString()
        };
    }
}
