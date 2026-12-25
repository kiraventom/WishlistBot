using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WishlistBot.Profiles;

namespace WishlistBot.Notification;

public static class NotificationRegistration
{
    public static IServiceCollection AddNotificationServices(this IServiceCollection services, bool runWorkers)
    {
        services.AddScoped<NotificationService>();
        services.AddScoped<NotificationDelivery>();
        AddWorker<NotificationDispatchService>();
        AddWorker<BackgroundNotificationService>();
        AddWorker<BirthdaySyncService>();
        AddWorker<ProfileSyncService>();
        return services;

        void AddWorker<T>() where T : BackgroundService
        {
            services.AddSingleton<T>();
            if (runWorkers)
                services.AddHostedService<T>(provider => provider.GetRequiredService<T>());
        }
    }
}
