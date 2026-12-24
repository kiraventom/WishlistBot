using WishlistBot.Keyboard;
using WishlistBot.Text;
using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Model.User;
using WishlistBot.Queries;
using WishlistBot.QueryParameters;
using WishlistBot.Renderers;
using WishlistBot.ViewModels;

namespace WishlistBot.BotMessages;

[AllowedTypes(QueryParameterType.WishId, QueryParameterType.ClaimWish, QueryParameterType.ReturnToMyClaims, QueryParameterType.SaveDraft, QueryParameterType.ShowHelp)]
[ChildMessage(typeof(CompactListMessage))]
[MessageFor(typeof(ShowWishQuery))]
public class ShowWishMessage(ILogger logger) : CommandScreen<ShowWishViewModel>(logger)
{
    protected override Task<ShowWishViewModel> ExecuteCommand(UserContext context, int userId, QueryParameterCollection parameters) =>
        new ShowWishCommand(Logger).Execute(context, userId, parameters);

    protected override (MessageText Text, BotKeyboard Keyboard, string AlertText) RenderView(ShowWishViewModel viewModel) =>
        ShowWishRenderer.RenderScreen(viewModel);
}
