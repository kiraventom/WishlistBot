using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types.Enums;

namespace WishlistBot;

internal class AppService(
    ITelegramBotClient client, UpdateDispatcher updates, ILogger<AppService> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var options = new ReceiverOptions { AllowedUpdates = [UpdateType.Message, UpdateType.CallbackQuery] };
        logger.LogInformation("Started listening");
        return client.ReceiveAsync((_, update, token) => updates.DispatchAsync(update, token),
            (_, _, _) => Task.CompletedTask, options, stoppingToken);
    }
}
