namespace Torpedo.Desktop;

internal static class GameIcon
{
    public static Icon Value { get; } = Load();
    private static Icon Load()
    {
        using var stream = typeof(GameIcon).Assembly.GetManifestResourceStream("Torpedo.Game.ico")
            ?? throw new InvalidDataException("原版图标资源缺失。");
        using var icon = new Icon(stream, new Size(32, 32));
        return (Icon)icon.Clone();
    }
}
