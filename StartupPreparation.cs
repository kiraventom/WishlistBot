using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WishlistBot.Model;
using WishlistBot.Model.User;

namespace WishlistBot;

public sealed class StartupPreparation(
    UserContext users, MediaStorageContext media, ILogger<StartupPreparation> logger)
{
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        await MigrateAsync(users, "user database", cancellationToken);
        await MigrateAsync(media, "media storage database", cancellationToken);
    }

    private async Task MigrateAsync(DbContext context, string description, CancellationToken cancellationToken)
    {
        var pending = (await context.Database.GetPendingMigrationsAsync(cancellationToken)).ToArray();
        if (pending.Length == 0)
        {
            logger.LogInformation("No pending migrations for the {Description}", description);
            return;
        }

        logger.LogInformation("Applying {Count} migration(s) to the {Description}: {Migrations}",
            pending.Length, description, string.Join(", ", pending));
        await context.Database.MigrateAsync(cancellationToken);
    }
}
