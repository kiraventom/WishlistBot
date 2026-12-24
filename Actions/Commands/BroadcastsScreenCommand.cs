using Microsoft.EntityFrameworkCore;
using WishlistBot.BotMessages;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class BroadcastsScreenCommand
{
    internal static BroadcastsViewModel Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var sender = userContext.Users
            .Include(u => u.ListPositions).ThenInclude(l => l.AdminBroadcastPage)
            .First(u => u.UserId == userId);

        var broadcasts = userContext.Broadcasts.AsNoTracking().AsEnumerable().Reverse().ToList();
        var totalCount = broadcasts.Count;

        var page = TextListMessageUtils.ResolvePage(parameters, totalCount, sender.ListPositions.AdminBroadcastPage,
            TextListMessageUtils.TableRowsPerPage);
        var rows = broadcasts.Skip(page.FirstIndex).Take(page.Count)
            .Select(broadcast => new BroadcastListRow(broadcast.GetShortText(), broadcast.BuildLink(),
                broadcast.DateTimeSent is not null, broadcast.Deleted)).ToList().AsReadOnly();
        return new(page, totalCount, broadcasts.Count(broadcast => broadcast.DateTimeSent is not null), rows)
        {
            CommonParameters = parameters.ToString()
        };
    }
}
