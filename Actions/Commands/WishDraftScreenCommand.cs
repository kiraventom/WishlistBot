using Serilog;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.Model;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;
using WishlistBot.Queries;
using WishlistBot.Queries.EditWish;
using WishlistBot.ViewModels;

using WishlistBot.BotMessages;

namespace WishlistBot.Actions.Commands;

internal sealed class WishDraftScreenCommand
{
    internal static Task<WishDraftViewModel> Execute(UserContext userContext, int userId, QueryParameterCollection parameters, bool canEdit)
    {
        var user = userContext.Users
            .Include(u => u.CurrentWish)
            .ThenInclude(w => w.Links)
            .Include(u => u.Wishes)
            .ThenInclude(w => w.Links)
            .First(u => u.UserId == userId);

        long wishId = 0;
        var isEditing = canEdit && parameters.Peek(QueryParameterType.WishId, out wishId);

        if (isEditing)
        {
            // Черновик принадлежит конкретному вишу: если остался чужой (прерванное
            // редактирование другого виша или новая правка после уведомления),
            // его выбрасываем, иначе правки уедут не в тот виш.
            if (user.CurrentWish is null || user.CurrentWish.OriginalId != wishId)
            {
                if (user.CurrentWish is not null)
                    userContext.WishDrafts.Remove(user.CurrentWish);

                var wish = user.Wishes.First(w => w.WishId == wishId);
                user.CurrentWish = WishDraftModel.FromWish(wish);
            }
        }

        var wishDraft = user.CurrentWish;

        // Тип виша переключается отдельным экраном подтверждения
        if (parameters.Pop(QueryParameterType.ToggleWishPermanence))
            wishDraft.IsPermanent = !wishDraft.IsPermanent;

        if (parameters.Pop(QueryParameterType.SetPriceTo, out var priceValue))
        {
            var price = (Price)priceValue;
            wishDraft.PriceRange = price;
        }

        if (parameters.Pop(QueryParameterType.ClearWishProperty, out var propertyTypeValue))
        {
            var propertyType = (WishPropertyType)propertyTypeValue;
            switch (propertyType)
            {
                case WishPropertyType.Price:
                    wishDraft.PriceRange = Price.NotSet;
                    break;
                case WishPropertyType.Description:
                    wishDraft.Description = null;
                    break;
                case WishPropertyType.Media:
                    wishDraft.MediaKey = null;
                    break;
                case WishPropertyType.Links:
                    wishDraft.Links.Clear();
                    break;
            }
        }

        return Task.FromResult(new WishDraftViewModel(
            IsEditing: isEditing,
            WishId: wishId,
            Name: wishDraft.Name,
            Description: wishDraft.Description,
            Links: wishDraft.Links.Select(link => link.Url).ToList().AsReadOnly(),
            MediaKey: wishDraft.MediaKey,
            PriceRange: wishDraft.PriceRange,
            IsPermanent: wishDraft.IsPermanent,
            ShowHelp: parameters.Pop(QueryParameterType.ShowHelp)) { CommonParameters = parameters.ToString() });
    }
}
