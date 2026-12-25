using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WishlistBot.Model.User;

namespace WishlistBot.Extra;

public class KeyboardCleaner(KeyboardCleanupQueue queue, IServiceScopeFactory scopes,
    TimeProvider clock, ILogger<KeyboardCleaner> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var running = new HashSet<Task>();
        try
        {
            await foreach (var job in queue.ReadAllAsync(stoppingToken))
            {
                running.RemoveWhere(t => t.IsCompleted);
                running.Add(CleanAsync(job, stoppingToken));
            }
        }
        finally
        {
            await Task.WhenAll(running);
        }
    }

    private async Task CleanAsync(KeyboardJob job, CancellationToken token)
    {
        try
        {
            var position = job.StartId;
            while (position >= 0)
            {
                await using (var scope = scopes.CreateAsyncScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<UserContext>();
                    var extra = await context.UserExtra.FirstOrDefaultAsync(e => e.UserId == job.UserId, token);
                    if (extra is null || extra.KeyboardCleaned)
                        break;

                    // Ещё один апдейт мог подготовить заявку до сохранения последнего шага.
                    position = Math.Min(position, extra.LastCleanedMessageId ?? position) - 1;
                    var sender = scope.ServiceProvider.GetRequiredService<IKeyboardEditor>();
                    await sender.ClearKeyboard(job.ChatId, position, suppressLog: true, cancellationToken: token);
                    extra.LastCleanedMessageId = position;
                    await context.SaveChangesAsync(token);
                }

                if (position >= 0)
                    await Task.Delay(TimeSpan.FromSeconds(1), clock, token);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            logger.LogError(ex, "Keyboard cleanup failed for user {UserId}", job.UserId);
        }
        finally
        {
            queue.Complete(job);
        }
    }
}
