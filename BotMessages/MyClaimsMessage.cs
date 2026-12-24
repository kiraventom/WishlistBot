using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;
using WishlistBot.Queries;
using WishlistBot.Text;
using WishlistBot.Media;
using WishlistBot.BotMessages.Friends;
using Microsoft.EntityFrameworkCore;

namespace WishlistBot.BotMessages;

[AllowedListPositions(ListPosition.Claim)]
[AllowedTypes(QueryParameterType.SetListPageTo, QueryParameterType.ClaimWish, QueryParameterType.WishId)]
[MessageFor(typeof(MyClaimsQuery))]
public class MyClaimsMessage(ILogger logger) : UserBotMessage(logger)
{
    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = MyClaimsRenderer.Render(MyClaimsScreenCommand.Execute(userContext, userId, parameters));
        return Task.CompletedTask;
    }
}
