using WishlistBot.Keyboard;
using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.Model;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;
using WishlistBot.Queries;
using WishlistBot.Queries.EditWish;
using WishlistBot.ViewModels;

namespace WishlistBot.BotMessages.EditWish;

public abstract class WishDraftMessage(ILogger logger) : CommandScreen<WishDraftViewModel>(logger)
{
    protected abstract bool CanEdit { get; }

    protected override Task<WishDraftViewModel> ExecuteCommand(UserContext userContext, int userId, QueryParameterCollection parameters) =>
        WishDraftScreenCommand.Execute(userContext, userId, parameters, CanEdit);

    protected override (MessageText Text, BotKeyboard Keyboard, string AlertText) RenderView(WishDraftViewModel viewModel)
    {
        var rendered = WishDraftRenderer.Render(viewModel);
        return (rendered.Text, rendered.Keyboard, rendered.AlertText);
    }
}
