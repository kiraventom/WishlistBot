using Microsoft.EntityFrameworkCore;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class MainMenuScreenCommand
{
    internal static MainMenuViewModel Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var user = userContext.Users
            .Include(u => u.Wishes)
            .Include(u => u.ClaimedWishes)
            .Include(u => u.Friends)
            .Include(u => u.Profile)
            .Include(u => u.Settings).First(u => u.UserId == userId);

        // «Включить» из главного меню: флаг включается сразу, экран настроек не открываем
        if (parameters.Pop(QueryParameterType.SetSettingsTo, out var newSettingsNum))
            user.Settings.SetFromEnum((SettingsEnum)newSettingsNum);

        var wishesCount = user.Wishes.Count;
        var claimsCount = user.ClaimedWishes.Count(wish => wish.HasVisibleClaim);
        var friendsCount = user.Friends.Count;

        return new(user.UserId, user.FirstName, user.TelegramId, user.Tag, user.GetSubscribeLink(),
            wishesCount, claimsCount, friendsCount, user.Profile.Birthday is null, user.Settings.ToEnum())
        {
            CommonParameters = parameters.ToString()
        };
    }
}
