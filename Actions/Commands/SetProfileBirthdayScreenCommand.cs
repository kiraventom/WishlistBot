using Microsoft.EntityFrameworkCore;
using WishlistBot.Model;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class SetProfileBirthdayScreenCommand
{
    internal static Task<SetProfileBirthdayViewModel> Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var user = userContext.Users.Include(u => u.Profile).First(u => u.UserId == userId);
        parameters.Pop(QueryParameterType.UserId, out _);
        user.BotState = BotState.ListenForBirthday;
        return Task.FromResult(new SetProfileBirthdayViewModel(user.Profile.Birthday?.ToString()) { CommonParameters = parameters.ToString() });
    }
}
