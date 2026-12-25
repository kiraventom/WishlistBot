using Microsoft.Extensions.DependencyInjection;

namespace WishlistBot.Media;

public static class MediaServices
{
    public static IServiceCollection AddMediaServices(this IServiceCollection services, bool runWorkers)
    {
        services.AddSingleton<EmojiPackState>();
        services.AddSingleton<AvatarPackService>();
        // Очереди до коммита принадлежат конкретному обновлению.
        services.AddScoped<EmojiPackService>();
        services.AddScoped<MediaStorage>();
        services.AddScoped<BotMessageSender>();
        services.AddScoped<IScreenSender>(provider => provider.GetRequiredService<BotMessageSender>());
        services.AddScoped<ICallbackAnswerer>(provider => provider.GetRequiredService<BotMessageSender>());
        services.AddScoped<IKeyboardEditor>(provider => provider.GetRequiredService<BotMessageSender>());
        services.AddScoped<MediaImportService>();
        services.AddScoped<MediaUpgradeService>();
        if (runWorkers)
        {
            services.AddHostedService<MediaImportWorker>();
            services.AddHostedService<MediaUpgradeWorker>();
            services.AddHostedService<EmojiPackMaintenanceService>();
        }
        return services;
    }
}

/// <summary>Ограничения Telegram общие для всех операций одного бота.</summary>
public sealed class EmojiPackState(TimeProvider clock) : IDisposable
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
