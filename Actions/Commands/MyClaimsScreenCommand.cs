using Microsoft.EntityFrameworkCore;
using WishlistBot.BotMessages;
using WishlistBot.Media;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class MyClaimsScreenCommand
{
    internal static MyClaimsViewModel Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var users = userContext.Users
            .Include(u => u.ListPositions).ThenInclude(u => u.ClaimPage)
            .Include(u => u.ClaimedWishes).ThenInclude(cw => cw.Owner).ThenInclude(owner => owner.Profile);

        var (sender, _) = UserBotMessage.GetSenderAndTarget(users, userId, parameters);

        if (parameters.Pop(QueryParameterType.ClaimWish))
        {
            parameters.Pop(QueryParameterType.WishId, out var wishId);
            var claimedWish = sender.ClaimedWishes.First(cw => cw.WishId == wishId);
            claimedWish.ClaimerId = null;
            userContext.SaveChanges();
        }

        var claimedWishes = sender.GetSortedClaimedWishes();

        var page = TextListMessageUtils.ResolvePage(parameters, claimedWishes.Count, sender.ListPositions.ClaimPage,
            TextListMessageUtils.TableRowsPerPage);
        var wishes = claimedWishes.Skip(page.FirstIndex).Take(page.Count).ToList();
        var rows = new List<ClaimRow>(wishes.Count);

        if (wishes.Count != 0)
        {
            var avatarIds = AvatarPackService.GetEmojiIds(wishes.Select(wish => wish.OwnerId));
            foreach (var wish in wishes)
                rows.Add(new(wish.Owner.FirstName, wish.Owner.TelegramId, wish.Owner.Tag,
                    avatarIds.GetValueOrDefault(wish.OwnerId), wish.Name,
                    wish.BuildLink(wish.Owner.SubscribeId, returnToClaims: true), wish.Owner.Profile?.Birthday));
        }

        return new(page, claimedWishes.Count, DateOnly.FromDateTime(DateTime.Now), rows.AsReadOnly())
        {
            CommonParameters = parameters.ToString()
        };
    }
}
