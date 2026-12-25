namespace WishlistBot;

public record BotPaths(string ConfigDirectory)
{
    public string ConfigFile => Path.Combine(ConfigDirectory, "config.json");
    public string LogDirectory => Path.Combine(ConfigDirectory, "logs");
}
