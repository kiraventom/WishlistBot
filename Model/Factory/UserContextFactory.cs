using Microsoft.EntityFrameworkCore;
using WishlistBot.Model.User;

namespace WishlistBot.Model.Factory;

public class UserDesignTimeContextFactory : DesignTimeContextFactory<UserContext>
{
    public override UserContext CreateDbContext(string[] args)
    {
        var config = LoadConfig(args);
        var builder = new DbContextOptionsBuilder<UserContext>();
        UserContext.ConfigureOptions(builder, config);

        return new UserContext(builder.Options);
    }
}

