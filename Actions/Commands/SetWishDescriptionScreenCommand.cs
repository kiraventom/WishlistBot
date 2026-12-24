using Microsoft.EntityFrameworkCore;
using WishlistBot.Model;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class SetWishDescriptionScreenCommand
{
    internal static Task<SetWishDescriptionViewModel> Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var user = userContext.Users.Include(u => u.CurrentWish).First(u => u.UserId == userId);
        var description = user.CurrentWish.Description;
        user.BotState = BotState.ListenForWishDescription;
        return Task.FromResult(new SetWishDescriptionViewModel(description) { CommonParameters = parameters.ToString() });
    }
}
