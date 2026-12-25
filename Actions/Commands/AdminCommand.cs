using WishlistBot.BotMessages;
using Serilog;
using WishlistBot.BotMessages.Admin;
using WishlistBot.Model.User;

namespace WishlistBot.Actions.Commands;

public class AdminCommand(ILogger logger, IScreenSender sender, MessageFactory messages) : Command(logger, sender)
{
   public const string CommandName = "/admin";
   public override string Name => CommandName;

   public override async Task ExecuteAsync(UserContext userContext, UserModel user, string actionText, CancellationToken cancellationToken = default)
   {
      if (user.IsAdmin)
      {
         await Sender.SendOrEdit(userContext, user.UserId, messages.Create<AdminMenuMessage>(), forceNewMessage: true, cancellationToken: cancellationToken);
      }
      else
      {
         Logger.Warning("{command} called, but [{id}] is not admin", Name, user.UserId);
      }
   }
}
