using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using WishlistBot.Model.User;

namespace WishlistBot;

internal class UpdateHandler(
    UserContext users, ITelegramBotClient client, MessageHandler messages,
    CallbackQueryHandler callbacks, ILogger<UpdateHandler> logger)
{
    public async Task HandleAsync(Update update, CancellationToken cancellationToken)
    {
        logger.LogInformation("Received update: {UpdateType}", update.Type);
        await using var transaction = await users.Database.BeginTransactionAsync(cancellationToken);
        if (update.Message is { } message)
        {
            var result = await messages.HandleAsync(message, cancellationToken);
            if (result.Cleanup)
                await client.DeleteMessage(message.Chat.Id, message.MessageId, cancellationToken);
        }

        if (update.CallbackQuery is { } callback)
            await callbacks.HandleAsync(callback, cancellationToken);

        await users.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
