using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using WishlistBot.BotMessages;
using WishlistBot.Extra;
using WishlistBot.Media;
using WishlistBot.Model.User;

namespace WishlistBot;

public sealed class UpdateDispatcher(IServiceScopeFactory scopes, ILogger<UpdateDispatcher> logger) : IDisposable
{
    // Keep overlapping inputs in order through commit and media cleanup. SQLite locks
    // writes synchronously, and cleanup must finish before another update can reuse a key.
    private readonly SemaphoreSlim _updates = new(1, 1);

    public async Task DispatchAsync(Update update, CancellationToken cancellationToken = default)
    {
        await _updates.WaitAsync(cancellationToken);
        try
        {
            await ProcessUpdateAsync(update, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to process update {UpdateId}", update.Id);
            await ReportFailureAsync(update, cancellationToken);
        }
        finally
        {
            _updates.Release();
        }
    }

    private async Task ProcessUpdateAsync(Update update, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var provider = scope.ServiceProvider;

        await provider.GetRequiredService<UpdateHandler>().HandleAsync(update, cancellationToken);

        try
        {
            provider.GetRequiredService<KeyboardCleanup>().Publish();
            await provider.GetRequiredService<MediaStorage>()
                .FlushAfterCommitAsync(provider.GetRequiredService<UserContext>(), cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Post-commit work failed for update {UpdateId}", update.Id);
        }
    }

    private async Task ReportFailureAsync(Update update, CancellationToken cancellationToken)
    {
        try
        {
            await using var recovery = scopes.CreateAsyncScope();
            await recovery.ServiceProvider.GetRequiredService<UpdateFailureHandler>()
                .ReportAsync(update, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            logger.LogCritical(exception, "Failed to recover from update {UpdateId}", update.Id);
        }
    }

    public void Dispose() => _updates.Dispose();
}

internal sealed class UpdateHandler(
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

internal sealed class UpdateFailureHandler(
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
