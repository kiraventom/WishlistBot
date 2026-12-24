using WishlistBot.Keyboard;
using WishlistBot.Queries.Admin.Broadcasts;
using WishlistBot.QueryParameters;
using WishlistBot.Text;
using WishlistBot.ViewModels;

namespace WishlistBot.Renderers;

internal static class BroadcastRenderer
{
    internal static (MessageText Text, BotKeyboard Keyboard) Render(BroadcastViewModel screen)
    {
        var keyboard = BotKeyboard.FromParameters(screen.CommonParameters);
        var text = new MessageText();

        if (screen.Details is { } broadcast)
        {
            text.Bold("Broadcast ")
               .Monospace(broadcast.BroadcastId.ToString());

            if (broadcast.DateTimeSent != null)
            {
                if (broadcast.QueuedCount > 0)
                {
                    text
                       .Bold(" is being sent, ")
                       .Monospace(broadcast.QueuedCount.ToString())
                       .Bold(" users are still waiting");

                    keyboard
                       .NewRow()
                       .AddButton<BroadcastQuery>("Cancel sending!",
                             new QueryParameter(QueryParameterType.SetBroadcastTo, broadcast.BroadcastId),
                             QueryParameter.CancelJob);
                }
                else
                {
                    text
                       .Bold(" was sent ")
                       .Date(broadcast.DateTimeSent.Value, "d", broadcast.DateTimeSent.Value.ToString("dd.MM.yyyy"))
                       .Bold(" at ")
                       .Date(broadcast.DateTimeSent.Value, "T", broadcast.DateTimeSent.Value.ToString("HH:mm:ss"))
                       .LineBreak();

                    if (broadcast.Deleted)
                    {
                        text
                           .Bold("Broadcast was deleted");
                    }
                    else
                    {
                        text
                           .Monospace(broadcast.ReceivedUsersCount.ToString())
                           .Bold(" out of ")
                           .Monospace(broadcast.TotalUsersCount.ToString())
                           .Bold(" users received it");

                        if (broadcast.ReceivedUsersCount != broadcast.TotalUsersCount)
                        {
                            keyboard
                               .NewRow()
                               .AddButton<ConfirmBroadcastQuery>($"Send to {broadcast.TotalUsersCount - broadcast.ReceivedUsersCount} users",
                                     new QueryParameter(QueryParameterType.SetBroadcastTo, broadcast.BroadcastId));
                        }
                    }

                    if (broadcast.ReceivedUsersCount != 0)
                    {
                        keyboard
                           .NewRow()
                           .AddButton<ConfirmDeleteBroadcastQuery>($"Delete from {broadcast.ReceivedUsersCount} users",
                                 new QueryParameter(QueryParameterType.SetBroadcastTo, broadcast.BroadcastId));
                    }
                }
            }
            else
            {
                text.Bold(" draft");
                keyboard
                   .NewRow()
                   .AddButton<ConfirmBroadcastQuery>($"Send to all users",
                         new QueryParameter(QueryParameterType.SetBroadcastTo, broadcast.BroadcastId));
            }

            text.Media(broadcast.MediaKey);

            text
               .BlockBreak()
               .Bold("Text: ")
               .LineBreak()
               .Monospace(broadcast.Text);

            keyboard
               .NewRow()
               .AddButton<BroadcastsQuery>("Back");
        }
        else
        {
            text.Italic("Create new broadcast");
            keyboard.AddButton<BroadcastsQuery>("Cancel");
        }

        return (text, keyboard);
    }
}
