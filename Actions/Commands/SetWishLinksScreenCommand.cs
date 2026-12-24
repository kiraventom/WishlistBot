using Microsoft.EntityFrameworkCore;
using WishlistBot.Model;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class SetWishLinksScreenCommand
{
    internal static Task<SetWishLinksViewModel> Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var user = userContext.Users.Include(u => u.CurrentWish).ThenInclude(w => w.Links).First(u => u.UserId == userId);
        var links = user.CurrentWish.Links.Select(link => link.Url).ToArray();
        user.BotState = BotState.ListenForWishLinks;
        return Task.FromResult(new SetWishLinksViewModel(links) { CommonParameters = parameters.ToString() });
    }
}
