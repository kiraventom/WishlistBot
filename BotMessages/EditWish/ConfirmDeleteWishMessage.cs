using Serilog;
using WishlistBot.Queries.EditWish;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;

namespace WishlistBot.BotMessages.EditWish;

[ChildMessage(typeof(EditWishMessage))]
[MessageFor(typeof(ConfirmDeleteWishQuery))]
public class ConfirmDeleteWishMessage(ILogger logger) : BotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = ConfirmDeleteWishRenderer.Render(
            ConfirmDeleteWishScreenCommand.Execute(userContext, userId, parameters));
        return Task.CompletedTask;
    }
}
