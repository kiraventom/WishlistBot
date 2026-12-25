using Serilog;
using WishlistBot.BotMessages;
using WishlistBot.Model.User;

namespace WishlistBot.Actions.Commands;

public class HelpCommand(ILogger logger, IScreenSender sender, MessageFactory messages) : Command(logger, sender)
{
   public override string Name => "/help";

   public override async Task ExecuteAsync(UserContext userContext, UserModel user, string actionText, CancellationToken cancellationToken = default)
   {
      await Sender.SendOrEdit(userContext, user.UserId, messages.Create<HelpMessage>(), forceNewMessage: true, cancellationToken: cancellationToken);
   }
}
