using Microsoft.EntityFrameworkCore;
using WishlistBot.Model.User;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class EditProfileScreenCommand
{
    internal static EditProfileViewModel Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var users = userContext.Users.Include(u => u.Profile);
        var sender = users.First(u => u.UserId == userId);

        // 🗑 рядом с заметками: чистим их и рисуем экран заново
        if (parameters.Pop(QueryParameterType.ClearWishProperty))
            sender.Profile.Notes = null;

        var showHelp = parameters.Pop(QueryParameterType.ShowHelp);
        return new(sender.Profile.Birthday, sender.Profile.Notes, sender.GetSubscribeLink(), DateTime.Now.Year, showHelp)
        {
            CommonParameters = parameters.ToString()
        };
    }
}
