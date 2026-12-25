using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;

namespace WishlistBot;

public static class Program
{
    private static async Task<int> Main()
    {
        var paths = new BotPaths(Path.Combine(Environment.CurrentDirectory, "config"));
        Serilog.Core.Logger logger = null;

        try
        {
            Directory.CreateDirectory(paths.LogDirectory);
            logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .WriteTo.File(Path.Combine(paths.LogDirectory, "WishlistBot.log"), rollingInterval: RollingInterval.Day)
                .WriteTo.Console(restrictedToMinimumLevel: LogEventLevel.Information)
                .CreateLogger();

            logger.Information("===== ENTRY POINT =====");
            Config config;
            try
            {
                config = Config.Read(paths.ConfigFile);
                config.Validate();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                or System.Text.Json.JsonException or InvalidOperationException)
            {
                logger.Fatal("Couldn't load the bot configuration ({ErrorType})", exception.GetType().Name);
                return 1;
            }

            var builder = Host.CreateApplicationBuilder();
            builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true
            }));
            builder.Services.AddSerilog(logger);
            builder.Services.AddWishlistBot(config, paths, runWorkers: true);
            await builder.Build().RunAsync();
            return 0;
        }
        catch (Exception exception)
        {
            if (logger is null)
                Console.Error.WriteLine("Couldn't open the application logs.");
            else
                logger.Fatal(exception, "WishlistBot terminated during startup or execution");

            return 1;
        }
        finally
        {
            if (logger is not null)
                await logger.DisposeAsync();
        }
    }
}
