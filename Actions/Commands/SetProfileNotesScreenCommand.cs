using Microsoft.EntityFrameworkCore;
using WishlistBot.Model;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class SetProfileNotesScreenCommand
{
    internal static SetProfileNotesViewModel Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var user = userContext.Users.Include(u => u.Profile).First(u => u.UserId == userId);
        user.BotState = BotState.ListerForProfileNotes;
        return new(user.Profile.Notes) { CommonParameters = parameters.ToString() };
    }
}
