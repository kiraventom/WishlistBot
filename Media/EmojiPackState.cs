namespace WishlistBot.Media;

/// <summary>Ограничения Telegram общие для всех операций одного бота.</summary>
public class EmojiPackState(TimeProvider clock) : IDisposable
{
    private long _retryTicks;

    internal HashSet<int> BlockedOwners { get; } = [];
    internal SemaphoreSlim StickerWrite { get; } = new(1, 1);

    public bool Enabled => clock.GetUtcNow().UtcTicks >= Interlocked.Read(ref _retryTicks);

    internal DateTime Disable()
    {
        var retryAt = clock.GetUtcNow().UtcDateTime + EmojiPackService.DisableOnFailure;
        Interlocked.Exchange(ref _retryTicks, retryAt.Ticks);
        return retryAt;
    }

    internal void Enable() => Interlocked.Exchange(ref _retryTicks, 0);

    public void Dispose() => StickerWrite.Dispose();
}
