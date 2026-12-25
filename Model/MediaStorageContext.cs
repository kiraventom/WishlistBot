using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace WishlistBot.Model;

public class MediaStorageContext : DbContext
{
    public DbSet<MediaItemModel> StoredMedia { get; set; }

    public MediaStorageContext(DbContextOptions<MediaStorageContext> options) : base(options)
    {
    }

    internal static void ConfigureOptions(DbContextOptionsBuilder builder, Config config) =>
        builder.UseSqlite(config.MediaStorageConnectionString);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MediaItemModel>().HasIndex(e => e.Key).IsUnique();
        modelBuilder.Entity<MediaItemModel>().HasIndex(e => e.TelegramFileId);
    }
}
