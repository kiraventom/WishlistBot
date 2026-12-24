using Microsoft.EntityFrameworkCore;
using WishlistBot.Model;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class SetWishNameScreenCommand
{
    internal static Task<SetWishNameViewModel> Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var user = userContext.Users
            .Include(u => u.CurrentWish)
            .Include(u => u.Wishes)
            .First(u => u.UserId == userId);

        var forceNewWish = parameters.Pop(QueryParameterType.ForceNewWish);

        // Предел вишей проверяем здесь, а не только отсутствием кнопки в меню:
        // старое сообщение с кнопкой живёт долго, и кап через него не обойти
        var isNewWish = forceNewWish || user.CurrentWish is null;
        if (isNewWish && WishLimits.IsFull(user.Wishes.Count))
        {
            user.BotState = BotState.Default;
            user.CurrentWish = null;
            return Task.FromResult(new SetWishNameViewModel(true, false, null) { CommonParameters = parameters.ToString() });
        }

        if (isNewWish)
            user.CurrentWish = null;

        user.BotState = BotState.ListenForWishName;
        return Task.FromResult(new SetWishNameViewModel(false, isNewWish, user.CurrentWish?.Name) { CommonParameters = parameters.ToString() });
    }
}
