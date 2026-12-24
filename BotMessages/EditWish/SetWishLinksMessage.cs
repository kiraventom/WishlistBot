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
[MessageFor(typeof(SetWishLinksQuery))]
public class SetWishLinksMessage(ILogger logger) : CommandScreen<SetWishLinksViewModel>(logger)
{
    protected override Task<SetWishLinksViewModel> ExecuteCommand(UserContext userContext, int userId, QueryParameterCollection parameters) =>
        SetWishLinksScreenCommand.Execute(userContext, userId, parameters);

    protected override (MessageText Text, BotKeyboard Keyboard, string AlertText) RenderView(SetWishLinksViewModel viewModel)
    {
        var rendered = SetWishLinksRenderer.Render(viewModel);
        return (rendered.Text, rendered.Keyboard, null);
    }
}
