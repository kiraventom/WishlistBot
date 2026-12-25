using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Telegram.Bot;
using WishlistBot.Media;
using WishlistBot.Model;
using WishlistBot.Model.User;
using WishlistBot.Notification;

namespace WishlistBot;

public sealed record BotPaths(string ConfigDirectory)
{
    public string ConfigFile => Path.Combine(ConfigDirectory, "config.json");
    public string LogDirectory => Path.Combine(ConfigDirectory, "logs");
}

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddWishlistBot(
        this IServiceCollection services, Config config, BotPaths paths, bool runWorkers = false)
    {
        services.AddSingleton(config);
        services.AddSingleton(paths);
        services.AddLogging();
        services.TryAddSingleton<Serilog.ILogger>(Serilog.Core.Logger.None);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(_ => CreateTelegramOptions(config));
        services.TryAddSingleton<ITelegramBotClient, TelegramBotClient>();
        services.AddDatabases();
        if (runWorkers)
            services.AddHostedService<StartupService>();

        services.AddMediaServices(runWorkers);
        services.AddNotificationServices(runWorkers);
        services.AddRoutes(runWorkers);

        services.AddSingleton<UpdateDispatcher>();
        services.AddScoped<UpdateHandler>();
        services.AddScoped<MessageHandler>();
        services.AddScoped<CallbackQueryHandler>();
        services.AddScoped<ActionHandler>();
        services.AddScoped<UpdateFailureHandler>();
        services.AddScoped<StartupPreparation>();

        if (runWorkers)
        {
            services.AddHostedService<AppService>();
            services.AddHostedService<ConsoleQuitService>();
        }

        return services;
    }

    private static void AddDatabases(this IServiceCollection services)
    {
        services.AddDbContextFactory<UserContext>((provider, options) =>
            UserContext.ConfigureOptions(options, provider.GetRequiredService<Config>()));
        services.AddDbContextFactory<MediaStorageContext>((provider, options) =>
            MediaStorageContext.ConfigureOptions(options, provider.GetRequiredService<Config>()));
    }

    private static TelegramBotClientOptions CreateTelegramOptions(Config config)
    {
        try
        {
            return new TelegramBotClientOptions(config.Token);
        }
        catch (ArgumentException)
        {
            throw new InvalidOperationException("Invalid Telegram bot token.");
        }
    }
}
