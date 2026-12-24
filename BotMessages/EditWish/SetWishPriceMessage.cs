using Serilog;
using WishlistBot.Queries.EditWish;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.Model;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;

using WishlistBot.ViewModels;

namespace WishlistBot.BotMessages.EditWish;

[ChildMessage(typeof(EditWishMessage))]
[MessageFor(typeof(SetWishPriceQuery))]
public class SetWishPriceMessage(ILogger logger) : ViewModelMessage<SetWishPriceViewModel>(logger)
{
    protected override Task<SetWishPriceViewModel> Collect(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        var user = userContext.Users.Include(u => u.CurrentWish).First(u => u.UserId == userId);
        foreach (var price in Price.GetValues<Price>())
        {
            Keyboard
               .NewRow()
               .AddButton<EditWishQuery>(MessageTextUtils.PriceToString(price), new QueryParameter(QueryParameterType.SetPriceTo, (int)price));
        }
        return Task.FromResult(new SetWishPriceViewModel(user.CurrentWish.PriceRange));
    }

    protected override void Render(SetWishPriceViewModel viewModel)
    {
        if (viewModel.PriceRange != Price.NotSet)
            Text.Bold("Текущая цена: ").Monospace(MessageTextUtils.PriceToString(viewModel.PriceRange)).LineBreak();

        Text.Verbatim("Укажите примерную цену виша:");
    }
}
