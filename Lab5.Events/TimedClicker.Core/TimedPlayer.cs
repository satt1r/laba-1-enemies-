namespace TimedClicker.Core;

public sealed class TimedPlayer
{
    private const double DefaultClickInterval = 0.5;

    public Cooldown Cooldown { get; } = new();
    public double ClickInterval { get; private set; } = DefaultClickInterval;
    public void ReduceCooldown() => ClickInterval = Math.Max(0.1, ClickInterval * 0.8);

    internal void Reset()
    {
        ClickInterval = DefaultClickInterval;
        Cooldown.Start(0);
    }
}
