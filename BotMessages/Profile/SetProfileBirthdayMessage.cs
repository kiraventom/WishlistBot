using WishlistBot.Keyboard;
using WishlistBot.Text;
using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using WishlistBot.Queries.Profile;

using WishlistBot.ViewModels;

namespace WishlistBot.BotMessages.Profile;

[ChildMessage(typeof(EditProfileMessage))]
[MessageFor(typeof(SetProfileBirthdayQuery))]
public class SetProfileBirthdayMessage(ILogger logger) : CommandScreen<SetProfileBirthdayViewModel>(logger)
{
    protected override Task<SetProfileBirthdayViewModel> ExecuteCommand(UserContext userContext, int userId, QueryParameterCollection parameters) =>
        SetProfileBirthdayScreenCommand.Execute(userContext, userId, parameters);

    protected override (MessageText Text, BotKeyboard Keyboard, string AlertText) RenderView(SetProfileBirthdayViewModel viewModel)
    {
        var rendered = SetProfileBirthdayRenderer.Render(viewModel);
        return (rendered.Text, rendered.Keyboard, null);
    }
}
