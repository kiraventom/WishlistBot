using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WishlistBot.Model.User;

namespace WishlistBot.Notification;

/// <summary>Ставит в очередь дайджесты дней рождения и напоминания о вишлисте.</summary>
public sealed class BackgroundNotificationService(
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<BackgroundNotificationService> logger) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Background notification service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunBirthdayDigestIfDue(clock.GetLocalNow().DateTime, cancellationToken: stoppingToken);
                await RunWishlistCleanupIfDue(clock.GetLocalNow().DateTime, cancellationToken: stoppingToken);
                await RunWishlistFillIfDue(clock.GetLocalNow().DateTime, cancellationToken: stoppingToken);
            }
            catch (Exception e) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(e, "Background notification check failed");
            }

            await Task.Delay(CheckInterval, clock, stoppingToken);
        }
    }

    public Task<int> RunBirthdayDigestIfDue(DateTime now, Func<UserContext, BirthdayDigest, Task> sendDigest = null,
        CancellationToken cancellationToken = default) =>
        RunIfDue(BirthdayNotificationService.StateName, now, BirthdaySchedule.ShouldRun,
            BirthdayNotificationService.BuildDigestsAsync, sendDigest,
            (queue, db, digest) => queue.EnqueueBirthdayDigest(db, digest.UserId,
                digest.Friends.Select(friend => friend.Friend.UserId)),
            null, cancellationToken);

    public Task<int> RunWishlistCleanupIfDue(DateTime now, Func<UserContext, int, Task> sendReminder = null,
        CancellationToken cancellationToken = default) =>
        RunIfDue(WishlistCleanupNotificationService.StateName, now,
            (time, last) => WishlistCleanupSchedule.IsRunTime(time) && last != DateOnly.FromDateTime(time),
            WishlistCleanupNotificationService.BuildRemindersAsync, sendReminder,
            (queue, db, id) => queue.EnqueueWishlistCleanup(db, id),
            WishlistCleanupNotificationService.MarkReminded, cancellationToken);

    public Task<int> RunWishlistFillIfDue(DateTime now, Func<UserContext, WishlistFillReminder, Task> sendReminder = null,
        CancellationToken cancellationToken = default) =>
        RunIfDue(WishlistFillNotificationService.StateName, now,
            (time, last) => WishlistFillSchedule.IsRunTime(time) && last != DateOnly.FromDateTime(time),
            WishlistFillNotificationService.BuildRemindersAsync, sendReminder,
            (queue, db, reminder) => queue.EnqueueWishlistFill(db, reminder.UserId, reminder.Holiday.Kind),
            (db, reminder, date) => WishlistFillNotificationService.MarkReminded(db, reminder.UserId, date),
            cancellationToken);

    private async Task<int> RunIfDue<T>(string name, DateTime now, Func<DateTime, DateOnly?, bool> isDue,
        Func<UserContext, DateOnly, CancellationToken, Task<List<T>>> build, Func<UserContext, T, Task> send,
        Action<NotificationService, UserContext, T> enqueue, Action<UserContext, T, DateOnly> mark,
        CancellationToken cancellationToken)
    {
        if (!isDue(now, null))
            return 0;

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<UserContext>();
        var queue = scope.ServiceProvider.GetRequiredService<NotificationService>();

        // Очередь и дата прохода фиксируются вместе, чтобы отменённый проход можно было повторить.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var state = await db.ScheduledNotifications.FirstOrDefaultAsync(row => row.Name == name, cancellationToken);
        if (!isDue(now, state?.LastRunDate))
            return 0;

        var today = DateOnly.FromDateTime(now);
        var items = await build(db, today, cancellationToken);
        foreach (var item in items)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (send is null)
                enqueue(queue, db, item);
            else
                await send(db, item);

            mark?.Invoke(db, item, today);
        }

        if (state is null)
        {
            state = new ScheduledNotificationModel { Name = name };
            db.ScheduledNotifications.Add(state);
        }

        state.LastRunDate = today;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("{schedule} for {today}: queued {sent} notification(s)", name, today, items.Count);
        return items.Count;
    }
}
