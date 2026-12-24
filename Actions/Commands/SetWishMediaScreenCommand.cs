using Microsoft.EntityFrameworkCore;
using WishlistBot.Model;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class SetWishMediaScreenCommand
{
    internal static Task<SetWishMediaViewModel> Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var user = userContext.Users.Include(u => u.CurrentWish).First(u => u.UserId == userId);
        var mediaKey = user.CurrentWish.MediaKey;
        user.BotState = BotState.ListenForWishMedia;
        return Task.FromResult(new SetWishMediaViewModel(mediaKey) { CommonParameters = parameters.ToString() });
    }
}
