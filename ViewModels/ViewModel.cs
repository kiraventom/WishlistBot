namespace WishlistBot.ViewModels;

/// <summary>Значения экрана и снимок общих параметров его кнопок после команды.</summary>
public abstract record ViewModel
{
    public string CommonParameters { get; init; }
}
