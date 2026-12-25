using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WishlistBot.BotMessages.Notification;
using WishlistBot.Model.User;

namespace WishlistBot.Notification;

/// <summary>
/// Доставка отложенных уведомлений.
///
/// Уведомление не должно обрывать то, что человек делает в боте, поэтому оно сначала
/// ложится в очередь (<see cref="PendingNotificationModel"/>) и ждёт, пока получатель
/// замолчит на <see cref="IdleMinutes"/> минут. Кто в бота давно не заходил — получает
/// уведомления сразу, на ближайшем тике.
///
/// Накопившиеся за время активности события друзей уходят одним сводным сообщением
/// (<see cref="MergedNotificationsMessage"/>), фоновые рассылки — каждая своим.
/// </summary>
public sealed class NotificationDispatchService(
    IDbContextFactory<UserContext> contexts,
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<NotificationDispatchService> logger) : BackgroundService
{
    /// <summary>Сколько получатель должен молчать, прежде чем ему уйдут уведомления.</summary>
    public const int IdleMinutes = 30;

    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Пауза между получателями: Telegram не любит больше ~30 сообщений в секунду, а рассылка
    /// уходит сразу всем, кто молчит. 50 мс — это 20 сообщений в секунду.
    /// </summary>
    public TimeSpan SendInterval { get; set; } = TimeSpan.FromMilliseconds(50);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Notification dispatch service started, idle threshold is {minutes} min", IdleMinutes);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchPending(clock.GetUtcNow().UtcDateTime, stoppingToken);
            }
            catch (Exception e) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(e, "Notification dispatch failed");
            }

            await Task.Delay(TickInterval, clock, stoppingToken);
        }
    }

    public async Task<int> DispatchPending(DateTime utcNow, CancellationToken cancellationToken = default)
    {
        List<int> recipients;
        await using (var db = await contexts.CreateDbContextAsync(cancellationToken))
        {
            recipients = await db.PendingNotifications
                .Select(pending => pending.RecepientId)
                .Distinct()
                .ToListAsync(cancellationToken);
        }

        var served = 0;
        foreach (var id in recipients)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await using (var scope = scopes.CreateAsyncScope())
            {
                var delivery = scope.ServiceProvider.GetRequiredService<NotificationDelivery>();
                if (!await delivery.TryDeliver(id, utcNow, cancellationToken))
                    continue;
            }

            ++served;
            if (SendInterval > TimeSpan.Zero)
                await Task.Delay(SendInterval, clock, cancellationToken);
        }

        return served;
    }
}
