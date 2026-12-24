using Serilog;
using WishlistBot.Queries;
using WishlistBot.Queries.EditWish;
using WishlistBot.Queries.Friends;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.Media;
using WishlistBot.Model;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;

using WishlistBot.ViewModels;

using WishlistBot.BotMessages;

namespace WishlistBot.Actions.Commands;

internal sealed class CompactListScreenCommand
{
    internal static Task<CompactListViewModel> Execute(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var users = userContext.Users
            .Include(u => u.CurrentWish)
            .Include(u => u.Wishes).ThenInclude(w => w.Links)
            .Include(u => u.WishViewSettings);

        var (sender, targetUser) = UserBotMessage.GetSenderAndTarget(users, userId, parameters);
        var isReadOnly = sender.UserId != targetUser.UserId;

        var wishViewSettings = sender.GetOrCreateViewerTarget<WishViewSettingsModel>(targetUser.UserId);

        if (parameters.Pop(QueryParameterType.ChangeWishSortOrder))
            wishViewSettings.Descending = !wishViewSettings.Descending;

        if (parameters.Pop(QueryParameterType.ChangeWishSortProperty))
        {
            var newSortProperty = wishViewSettings.SortProperty + 1;
            if (Enum.IsDefined(newSortProperty))
                wishViewSettings.SortProperty = newSortProperty;
            else
                wishViewSettings.SortProperty = SortProperty.Default;
        }

        if (parameters.Pop(QueryParameterType.WishFilterToggleUnclaimed))
            wishViewSettings.OnlyUnclaimed = !wishViewSettings.OnlyUnclaimed;

        var totalCount = targetUser.Wishes.Count;

        var returnToFriends = parameters.Peek(QueryParameterType.ReturnToFriends);
        if (totalCount == 0)
            return Task.FromResult(new CompactListViewModel(isReadOnly, returnToFriends, null, 0, 0,
                default, false, false, default, false, []) { CommonParameters = parameters.ToString() });

        // Фильтр «Все / Без брони» имеет смысл только когда в списке есть и забронированные,
        // и незабронированные: если все забронированы или ни один — он ничего не меняет
        var bookedCount = targetUser.Wishes.Count(wish => wish.HasVisibleClaim);
        var showFilter = isReadOnly && bookedCount > 0 && bookedCount < totalCount;

        // Недоступный фильтр не должен оставлять список отфильтрованным: иначе выйдет
        // пустой экран без кнопки, чтобы вернуться к полному списку
        if (!showFilter)
            wishViewSettings.OnlyUnclaimed = false;

        var sortedWishes = targetUser.GetSortedWishes(wishViewSettings).ToList();

        if (!isReadOnly)
            sender.CurrentWish = null;

        var page = TextListMessageUtils.ResolvePage(parameters, sortedWishes.Count, wishViewSettings, CompactListMessage.WishesPerPage);
        var wishesOnPage = sortedWishes.GetRange(page.FirstIndex, page.Count);
        var emojiIds = MediaStorage.GetEmojiIds(wishesOnPage.Select(wish => wish.MediaKey));
        var rows = new List<CompactWishRow>(page.Count);

        foreach (var wish in wishesOnPage)
        {
            CompactListMention claimer = null;
            if (isReadOnly && wish.HasVisibleClaim)
            {
                userContext.Entry(wish).Reference(w => w.Claimer).Load();
                claimer = new CompactListMention("БРОНЬ", wish.Claimer.Tag, wish.Claimer.TelegramId);
            }

            rows.Add(new CompactWishRow(wish.Name, wish.BuildLink(targetUser.SubscribeId), wish.PriceRange,
                wish.IsPermanent, !string.IsNullOrEmpty(wish.Description), wish.Links.FirstOrDefault()?.Url,
                wish.MediaKey is not null,
                wish.MediaKey is null ? null : emojiIds.GetValueOrDefault(wish.MediaKey), claimer));
        }

        var owner = isReadOnly ? new CompactListMention(targetUser.FirstName, targetUser.Tag, targetUser.TelegramId) : null;
        return Task.FromResult(new CompactListViewModel(isReadOnly, returnToFriends, owner, totalCount, sortedWishes.Count,
            page, showFilter, wishViewSettings.OnlyUnclaimed, wishViewSettings.SortProperty, wishViewSettings.Descending, rows.AsReadOnly()) { CommonParameters = parameters.ToString() });
    }
}
