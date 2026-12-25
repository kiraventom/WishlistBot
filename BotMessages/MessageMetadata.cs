using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Reflection;
using WishlistBot.Model.User;
using WishlistBot.QueryParameters;

namespace WishlistBot.BotMessages;

/// <summary>
/// Что экрану разрешено: какие параметры запроса он принимает
/// (<see cref="AllowedTypesAttribute"/>) и страницы каких списков ему можно менять
/// (<see cref="AllowedListPositionsAttribute"/>). Атрибуты наследуются по цепочке
/// <see cref="ChildMessageAttribute"/> от родительского экрана.
///
/// Результат разбора кэшируется по типу экрана: атрибуты не меняются в рантайме,
/// а рефлексия на каждый апдейт не нужна.
/// </summary>
internal static class MessageMetadata
{
    private static readonly ConcurrentDictionary<Type, IReadOnlyCollection<QueryParameterType>> AllowedTypes = new();
    private static readonly ConcurrentDictionary<Type, IReadOnlyCollection<ListPosition>> AllowedPositions = new();

    public static IReadOnlyCollection<QueryParameterType> GetAllowedTypes(Type messageType) =>
        AllowedTypes.GetOrAdd(messageType, CollectAllowedTypes);

    public static IReadOnlyCollection<ListPosition> GetAllowedListPositions(Type messageType) =>
        AllowedPositions.GetOrAdd(messageType, CollectAllowedListPositions);

    private static IReadOnlyCollection<QueryParameterType> CollectAllowedTypes(Type messageType)
    {
        var allAllowedTypes = new HashSet<QueryParameterType>(CollectParentAllowedTypes(messageType));

        foreach (var allowedTypesAttribute in messageType.GetCustomAttributes<AllowedTypesAttribute>())
            allAllowedTypes.UnionWith(allowedTypesAttribute.AllowedTypes);

        return allAllowedTypes.ToFrozenSet();
    }

    private static IReadOnlyCollection<QueryParameterType> CollectParentAllowedTypes(Type messageType)
    {
        var parentType = GetParentMessageType(messageType);
        return parentType is null ? [] : GetAllowedTypes(parentType);
    }

    private static IReadOnlyCollection<ListPosition> CollectAllowedListPositions(Type messageType)
    {
        var allAllowedPositions = new HashSet<ListPosition>(CollectParentAllowedListPositions(messageType));

        foreach (var allowedPositionsAttribute in messageType.GetCustomAttributes<AllowedListPositionsAttribute>())
            allAllowedPositions.UnionWith(allowedPositionsAttribute.AllowedPositions);

        return allAllowedPositions.ToFrozenSet();
    }

    private static IReadOnlyCollection<ListPosition> CollectParentAllowedListPositions(Type messageType)
    {
        var parentType = GetParentMessageType(messageType);
        return parentType is null ? [] : GetAllowedListPositions(parentType);
    }

    private static Type GetParentMessageType(Type messageType) =>
        messageType.GetCustomAttribute<ChildMessageAttribute>()?.ParentMessageType;
}
