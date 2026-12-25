using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.BotMessages;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;

namespace WishlistBot.Actions;

public sealed class ShowWishFlow(ILogger logger, BotMessageSender sender, ShowWishCommand command)
{
    public async Task<ShowWishMessage> Execute(
        UserContext userContext,
        UserModel user,
        QueryParameterCollection parameters)
    {
        var message = new ShowWishMessage(logger);
        message.Prepare(userContext, user, parameters);
        var view = await command.Execute(userContext, user.UserId, parameters);

        message.RenderScreen(view, parameters);
        message.Complete(parameters);

        var sent = await sender.SendPrepared(user, message);
        message.ApplyDelivery(user, sent);
        return message;
    }
}
