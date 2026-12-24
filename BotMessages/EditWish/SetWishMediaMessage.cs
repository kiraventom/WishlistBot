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
[MessageFor(typeof(SetWishMediaQuery))]
public class SetWishMediaMessage(ILogger logger) : CommandScreen<SetWishMediaViewModel>(logger)
{
    protected override Task<SetWishMediaViewModel> ExecuteCommand(UserContext userContext, int userId, QueryParameterCollection parameters) =>
        SetWishMediaScreenCommand.Execute(userContext, userId, parameters);

    protected override (MessageText Text, BotKeyboard Keyboard, string AlertText) RenderView(SetWishMediaViewModel viewModel)
    {
        var rendered = SetWishMediaRenderer.Render(viewModel);
        return (rendered.Text, rendered.Keyboard, null);
    }
}
