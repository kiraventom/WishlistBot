using System.Collections.Concurrent;
using System.Threading.Channels;

namespace WishlistBot.Extra;

internal readonly record struct KeyboardJob(int UserId, long ChatId, int StartId);

public class KeyboardCleanupQueue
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
