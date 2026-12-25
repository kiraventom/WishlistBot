using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Telegram.Bot.Types;
using WishlistBot.Extra;
using WishlistBot.Media;
using WishlistBot.Model.User;

namespace WishlistBot;

public class UpdateDispatcher(IServiceScopeFactory scopes, ILogger<UpdateDispatcher> logger) : IDisposable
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
