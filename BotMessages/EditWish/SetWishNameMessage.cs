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
[AllowedTypes(QueryParameterType.ForceNewWish)]
[MessageFor(typeof(SetWishNameQuery))]
public class SetWishNameMessage(ILogger logger) : CommandScreen<SetWishNameViewModel>(logger)
{
    protected override Task<SetWishNameViewModel> ExecuteCommand(UserContext userContext, int userId, QueryParameterCollection parameters) =>
        SetWishNameScreenCommand.Execute(userContext, userId, parameters);

    protected override (MessageText Text, BotKeyboard Keyboard, string AlertText) RenderView(SetWishNameViewModel viewModel)
    {
        var rendered = SetWishNameRenderer.Render(viewModel);
        return (rendered.Text, rendered.Keyboard, null);
    }
}
