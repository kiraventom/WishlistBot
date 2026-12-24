using Microsoft.EntityFrameworkCore;
using WishlistBot.Model;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class SetWishPriceScreenCommand
{
    internal static Task<SetWishPriceViewModel> Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var user = userContext.Users.Include(u => u.CurrentWish).First(u => u.UserId == userId);
        return Task.FromResult(new SetWishPriceViewModel(user.CurrentWish.PriceRange) { CommonParameters = parameters.ToString() });
    }
}
