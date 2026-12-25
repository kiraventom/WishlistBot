using System.Reflection;

namespace WishlistBot.Model.User;

// CLR инициализирует поле один раз на тип связи, включая конкурентный первый вызов.
internal static class ViewerTargetProperty<T>
{
    internal static readonly PropertyInfo Value = typeof(UserModel).GetProperties()
        .FirstOrDefault(property => property.PropertyType == typeof(List<T>));
}
