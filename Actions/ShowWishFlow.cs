using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.BotMessages;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;

namespace WishlistBot.Actions;

internal static class ShowWishFlow
{
    public static async Task<ShowWishMessage> Execute(
        UserContext userContext,
        UserModel user,
        QueryParameterCollection parameters,
        ILogger logger,
        BotMessageSender sender)
    {
        var message = new ShowWishMessage(logger);
        message.Prepare(userContext, user, parameters);
        var view = await new ShowWishCommand(logger).Execute(userContext, user.UserId, parameters);

        message.RenderScreen(view, parameters);
        message.Complete(parameters);

        var sent = await sender.SendPrepared(user, message);
        message.ApplyDelivery(user, sent);
        return message;
    }
}
