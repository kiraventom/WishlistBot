using Microsoft.EntityFrameworkCore;

namespace WishlistBot.Model.Factory;

public class MediaStorageDesignTimeContextFactory : DesignTimeContextFactory<MediaStorageContext>
{
    public override MediaStorageContext CreateDbContext(string[] args)
    {
        var config = LoadConfig(args);
        var builder = new DbContextOptionsBuilder<MediaStorageContext>();
        MediaStorageContext.ConfigureOptions(builder, config);

        return new MediaStorageContext(builder.Options);
    }
}
