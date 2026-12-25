using Serilog;
using WishlistBot.Model.User;

namespace WishlistBot.Actions;

public abstract class UserAction(ILogger logger, IScreenSender sender)
{
   protected ILogger Logger { get; } = logger;
   protected IScreenSender Sender { get; } = sender;

   public abstract string Name { get; }

   public abstract Task ExecuteAsync(UserContext userContext, UserModel userModel, string actionText, CancellationToken cancellationToken = default);

   public virtual bool ShouldCleanup(string actionText) => false;
}
