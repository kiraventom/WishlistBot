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
