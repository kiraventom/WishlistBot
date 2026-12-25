using Microsoft.Extensions.Logging;
using WishlistBot.Actions;
using WishlistBot.Model.User;

namespace WishlistBot;

internal class ActionHandler(
    UserContext userContext, ActionFactory actions, ILogger<ActionHandler> logger)
{
    public async Task<HandleResult> ExecuteAsync(UserModel user, string actionText, string fullText, CancellationToken cancellationToken)
    {
        var action = actions.Find(actionText);
        if (action is null)
        {
            logger.LogWarning("Action '{actionText}' does not match any of actions: [ {actions} ]", actionText, string.Join(", ", actions.Names));
            return false;
        }

        await action.ExecuteAsync(userContext, user, fullText, cancellationToken);
        return new HandleResult { Success = true, Cleanup = action.ShouldCleanup(fullText) };
    }
}
