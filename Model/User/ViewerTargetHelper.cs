using System.Reflection;

namespace WishlistBot.Model.User;

public static class ViewerTargetBuilder
{
    // CLR инициализирует единственное поле на каждый тип связи, включая конкурентный первый вызов.
    private static class Property<T>
    {
        internal static readonly PropertyInfo Value = typeof(UserModel).GetProperties()
            .FirstOrDefault(pi => pi.PropertyType == typeof(List<T>));
    }

    public static T GetOrCreateViewerTarget<T>(UserModel userModel, int targetId) where T : IViewerTarget, new()
    {
        var property = Property<T>.Value
            ?? throw new NotSupportedException($"Property of type 'List<{typeof(T).Name}>' not found in '{userModel.GetType().Name}'");
        var typedList = (List<T>)property.GetValue(userModel);

        var target = typedList.FirstOrDefault(wvs => wvs.TargetId == targetId);
        if (target is null)
        {
            target = new T() { TargetId = targetId, ViewerId = userModel.UserId };
            typedList.Add(target);
        }

        return target;
    }
}
