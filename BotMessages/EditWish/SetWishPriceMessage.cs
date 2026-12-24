using WishlistBot.Keyboard;
using WishlistBot.Text;
using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Queries.EditWish;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;

using WishlistBot.ViewModels;

namespace WishlistBot.BotMessages.EditWish;

[ChildMessage(typeof(EditWishMessage))]
[MessageFor(typeof(SetWishPriceQuery))]
public class SetWishPriceMessage(ILogger logger) : CommandScreen<SetWishPriceViewModel>(logger)
{
    protected override Task<SetWishPriceViewModel> ExecuteCommand(UserContext userContext, int userId, QueryParameterCollection parameters) =>
        SetWishPriceScreenCommand.Execute(userContext, userId, parameters);

    protected override (MessageText Text, BotKeyboard Keyboard, string AlertText) RenderView(SetWishPriceViewModel viewModel)
    {
        var rendered = SetWishPriceRenderer.Render(viewModel);
        return (rendered.Text, rendered.Keyboard, null);
    }
}
