using WishlistBot.Keyboard;
using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Queries;
using WishlistBot.Queries.EditWish;
using WishlistBot.Queries.Friends;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.Media;
using WishlistBot.Model;
using WishlistBot.Model.User;
using Microsoft.EntityFrameworkCore;

using WishlistBot.ViewModels;

namespace WishlistBot.BotMessages;

[AllowedListPositions(ListPosition.Friend)]
[AllowedTypes(QueryParameterType.ReturnToFriends, QueryParameterType.SetListPageTo, QueryParameterType.ChangeWishSortOrder, QueryParameterType.ChangeWishSortProperty, QueryParameterType.WishFilterToggleUnclaimed)]
[MessageFor(typeof(CompactListQuery))]
public class CompactListMessage(ILogger logger) : CommandScreen<CompactListViewModel>(logger)
{
    /// <summary>Виши в таблице крупнее, чем строки остальных списков: 10 на страницу.</summary>
    public const int WishesPerPage = TextListMessageUtils.TableRowsPerPage;

    protected override Task<CompactListViewModel> ExecuteCommand(UserContext userContext, int userId, QueryParameterCollection parameters) =>
        CompactListScreenCommand.Execute(userContext, userId, parameters);

    protected override (MessageText Text, BotKeyboard Keyboard, string AlertText) RenderView(CompactListViewModel viewModel)
    {
        var rendered = CompactListRenderer.Render(viewModel);
        return (rendered.Text, rendered.Keyboard, null);
    }
}
