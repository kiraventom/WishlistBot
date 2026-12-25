using Microsoft.Extensions.Logging;
using Telegram.Bot.Types;
using WishlistBot.BotMessages;
using WishlistBot.Model.User;

namespace WishlistBot;

internal class UpdateFailureHandler(
    UserContext users, IScreenSender sender, ICallbackAnswerer answers, MessageFactory messages,
    ILogger<UpdateFailureHandler> logger)
{
    public async Task ReportAsync(Update update, CancellationToken cancellationToken)
    {
        var callback = update.CallbackQuery;
        if (callback is not null)
        {
            try
            {
                await answers.AnswerCallbackQuery(callback.Id, null, cancellationToken: cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                logger.LogError(exception, "Failed to answer callback query {CallbackId}", callback.Id);
            }
        }

        var source = callback?.From ?? update.Message?.From;
        if (source is null)
            return;

        try
        {
            await using var transaction = await users.Database.BeginTransactionAsync(cancellationToken);
            var user = users.GetOrAddUser(source.Id, source.FirstName, source.Username);
            await sender.SendOrEdit(users, user.UserId, messages.Create<InvalidMessage>(),
                forceNewMessage: true, cancellationToken: cancellationToken);
            await users.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogCritical(exception, "Failed to report failure to {TelegramId}", source.Id);
        }
    }
}
