using Serilog;
using WishlistBot.Actions.Commands;
using WishlistBot.Renderers;
using WishlistBot.Queries.Admin.Broadcasts;
using WishlistBot.QueryParameters;
using WishlistBot.Model.User;

namespace WishlistBot.BotMessages.Admin.Broadcasts;

public class FinishAddBroadcastMessage : BotMessage
{
    private readonly BroadcastModel _newBroadcastModel;

    public FinishAddBroadcastMessage(ILogger logger, BroadcastModel newBroadcastModel) : base(logger)
    {
        _newBroadcastModel = newBroadcastModel;
    }

    protected override Task BuildScreen(UserContext userContext, int userId, QueryParameterCollection parameters)
    {
        (Text, Keyboard) = FinishAddBroadcastRenderer.Render(FinishAddBroadcastScreenCommand.Execute(userContext, parameters, Logger, _newBroadcastModel));
        return Task.CompletedTask;
    }
}
