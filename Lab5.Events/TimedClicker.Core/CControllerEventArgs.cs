namespace TimedClicker.Core;

public delegate void ControllerEventHandler(object? sender, CControllerEventArgs e);

public sealed class CControllerEventArgs : EventArgs
{
    public Collectable? Object { get; }
    public double Points { get; }
    public string Message { get; }

    public CControllerEventArgs(Collectable? @object = null, double points = 0, string message = "")
    {
        Object = @object;
        Points = points;
        Message = message;
    }
}
