using WishlistBot.QueryParameters;
using WishlistBot.ViewModels;

namespace WishlistBot.Actions.Commands;

internal static class StaticScreenCommand
{
    internal static StaticScreenViewModel Execute(StaticScreenKind kind, QueryParameterCollection parameters) =>
        new(kind) { CommonParameters = parameters.ToString() };
}
