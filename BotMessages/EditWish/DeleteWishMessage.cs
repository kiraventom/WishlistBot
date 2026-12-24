using WishlistBot.Keyboard;
using WishlistBot.Text;
using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Queries.EditWish;
using WishlistBot.Queries;
using WishlistBot.Notification;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;
using WishlistBot.ViewModels;

namespace WishlistBot.BotMessages.EditWish;

[AllowedTypes(QueryParameterType.WishId)]
[ChildMessage(typeof(ConfirmDeleteWishMessage))]
[MessageFor(typeof(DeleteWishQuery))]
public class DeleteWishMessage(ILogger logger) : CommandScreen<DeleteWishViewModel>(logger)
{
    protected override Task<DeleteWishViewModel> ExecuteCommand(UserContext userContext, int userId, QueryParameterCollection parameters) =>
        new DeleteWishScreenCommand(Logger).Execute(userContext, userId, parameters);

    protected override (MessageText Text, BotKeyboard Keyboard, string AlertText) RenderView(DeleteWishViewModel viewModel)
    {
        var rendered = DeleteWishRenderer.Render(viewModel);
        return (rendered.Text, rendered.Keyboard, null);
    }
}
