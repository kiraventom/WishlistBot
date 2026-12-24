using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Queries;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;
using WishlistBot.Queries.Profile;
using WishlistBot.Text;

namespace WishlistBot.BotMessages.Profile;

[AllowedTypes(QueryParameterType.ShowHelp, QueryParameterType.ClearWishProperty)]
[MessageFor(typeof(EditProfileQuery))]
public class EditProfileMessage(ILogger logger) : BotMessage(logger)
{

    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard, AlertText) = EditProfileRenderer.Render(
            EditProfileScreenCommand.Execute(userContext, userId, parameters));
        return Task.CompletedTask;
    }
}
