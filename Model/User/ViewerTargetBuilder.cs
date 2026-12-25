namespace WishlistBot.Model.User;

public static class ViewerTargetBuilder
{
    public static T GetOrCreateViewerTarget<T>(UserModel userModel, int targetId) where T : IViewerTarget, new()
    {
        var property = ViewerTargetProperty<T>.Value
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
