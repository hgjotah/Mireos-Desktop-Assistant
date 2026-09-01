namespace DesktopAssistant.Core.Interfaces;

public struct WindowRect
{
    public double Left;
    public double Top;
    public double Right;
    public double Bottom;
    
    public double Width => Right - Left;
    public double Height => Bottom - Top;
}

public struct WindowInfo
{
    public IntPtr Handle;
    public string Title;
    public WindowRect Bounds;

    public bool IntersectsWith(double x, double y, double width = 0, double height = 0)
    {
        return x >= Bounds.Left && x <= Bounds.Right &&
               y >= Bounds.Top && y <= Bounds.Bottom;
    }
}

public interface IWindowTracker
{
    List<WindowInfo> GetVisibleWindows();
}
