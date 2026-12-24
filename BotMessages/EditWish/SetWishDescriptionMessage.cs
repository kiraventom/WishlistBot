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
[MessageFor(typeof(SetWishDescriptionQuery))]
public class SetWishDescriptionMessage(ILogger logger) : CommandScreen<SetWishDescriptionViewModel>(logger)
{
    protected override Task<SetWishDescriptionViewModel> ExecuteCommand(UserContext userContext, int userId, QueryParameterCollection parameters) =>
        SetWishDescriptionScreenCommand.Execute(userContext, userId, parameters);

    protected override (MessageText Text, BotKeyboard Keyboard, string AlertText) RenderView(SetWishDescriptionViewModel viewModel)
    {
        var rendered = SetWishDescriptionRenderer.Render(viewModel);
        return (rendered.Text, rendered.Keyboard, null);
    }
}
