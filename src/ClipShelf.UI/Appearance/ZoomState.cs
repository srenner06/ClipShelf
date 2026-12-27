namespace ClipShelf.UI.Appearance;

public sealed class ZoomState
{
    public const int Normal = 100;

    private static readonly int[] Levels = [75, 80, 90, Normal, 110, 125, 150, 175, 200];

    public event Action? Changed;

    public int Percent { get; private set; } = Normal;

    public void In() => Use(Levels.FirstOrDefault(l => l > Percent, Percent));

    public void Out() => Use(Levels.LastOrDefault(l => l < Percent, Percent));

    public void Reset() => Use(Normal);

    public void Use(int percent)
    {
        var level = Levels.MinBy(l => Math.Abs(l - percent));
        if (level == Percent)
            return;

        Percent = level;
        Changed?.Invoke();
    }
}
