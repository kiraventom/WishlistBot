using Serilog;

namespace WishlistBot.Actions.Commands;

public abstract class Command(ILogger logger, IScreenSender sender) : UserAction(logger, sender);
