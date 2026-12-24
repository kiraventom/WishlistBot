using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.QueryParameters;
using WishlistBot.Model;
using WishlistBot.Model.User;
using WishlistBot.Queries.Profile;

namespace WishlistBot.BotMessages.Profile;

[ChildMessage(typeof(EditProfileMessage))]
[MessageFor(typeof(SetProfileNotesQuery))]
public class SetProfileNotesMessage(ILogger logger) : BotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = SetProfileNotesRenderer.Render(SetProfileNotesScreenCommand.Execute(userContext, userId, parameters));
        return Task.CompletedTask;
    }
}
