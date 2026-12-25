using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WishlistBot.Model.User;

namespace WishlistBot.Extra;

internal readonly record struct KeyboardJob(int UserId, long ChatId, int StartId);

/// <summary>Заявка принадлежит транзакции обновления до её успешного завершения.</summary>
public sealed class KeyboardCleanup(KeyboardCleanupQueue queue)
{
    private KeyboardJob? _pending;

    public void Prepare(UserContext userContext, UserModel user)
    {
        if (user.LastBotMessageId is not { } lastMessage)
            return;

        var extra = userContext.UserExtra.FirstOrDefault(e => e.UserId == user.UserId);
        if (extra is null)
        {
            extra = new UserExtraModel { UserId = user.UserId };
            userContext.UserExtra.Add(extra);
            userContext.SaveChanges();
        }

        if (!extra.KeyboardCleaned)
            _pending = new KeyboardJob(user.UserId, user.TelegramId, extra.LastCleanedMessageId ?? lastMessage);
    }

    public void Publish()
    {
        if (_pending is not { } job)
            return;

        queue.Enqueue(job);
        _pending = null;
    }
}

public sealed class KeyboardCleanupQueue
{
    private readonly ConcurrentDictionary<int, byte> _active = new();
    private readonly Channel<KeyboardJob> _jobs = Channel.CreateUnbounded<KeyboardJob>(
        new UnboundedChannelOptions { SingleReader = true });

    internal void Enqueue(KeyboardJob job)
    {
        if (_active.TryAdd(job.UserId, 0))
            _jobs.Writer.TryWrite(job);
    }

    internal IAsyncEnumerable<KeyboardJob> ReadAllAsync(CancellationToken token) => _jobs.Reader.ReadAllAsync(token);
    internal void Complete(KeyboardJob job) => _active.TryRemove(job.UserId, out _);
}

public sealed class KeyboardCleaner(KeyboardCleanupQueue queue, IServiceScopeFactory scopes,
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
