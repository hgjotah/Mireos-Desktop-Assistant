using System.Runtime.InteropServices;
using System.Text;
using DesktopAssistant.Core.Interfaces;

namespace DesktopAssistant.SystemIntegration;

public class WindowTracker : IWindowTracker
{
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr hWnd, out WindowRect lpRect);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out NativeRect pvAttribute, int cbAttribute);

    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
    private static extern int DwmGetWindowAttributeInt(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    private const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
    private const int DWMWA_CLOAKED = 14;
    private const int SM_CXSCREEN = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    public List<WindowInfo> GetVisibleWindows()
    {
        var windows = new List<WindowInfo>();

        EnumWindows((hWnd, lParam) =>
        {
            if (IsWindowVisible(hWnd))
            {
                int length = GetWindowTextLength(hWnd);
                if (length == 0) return true;

                StringBuilder builder = new StringBuilder(length + 1);
                GetWindowText(hWnd, builder, builder.Capacity);

                string title = builder.ToString();
                
                if (!string.IsNullOrWhiteSpace(title) && 
                    title != "Program Manager" && 
                    title != "Mireos Avatar" && 
                    title != "Start" &&
                    title != "Windows Input Experience" &&
                    !title.Contains("NVIDIA") &&
                    !title.Contains("Desktop Window Manager"))
                {
                    // Check if window is cloaked (visible but hidden to user, common in UWP apps)
                    DwmGetWindowAttributeInt(hWnd, DWMWA_CLOAKED, out int cloaked, sizeof(int));
                    if (cloaked != 0) return true;

                    // Use DWM to get real bounds without invisible shadow areas (in pixels)
                    if (DwmGetWindowAttribute(hWnd, DWMWA_EXTENDED_FRAME_BOUNDS, out NativeRect nativeRect, Marshal.SizeOf<NativeRect>()) == 0)
                    {
                        // Convert pixels to DIPs for WPF
                        double scale = GetSystemMetrics(SM_CXSCREEN) / System.Windows.SystemParameters.PrimaryScreenWidth;
                        if (scale <= 0) scale = 1.0;
                        
                        var rect = new WindowRect
                        {
                            Left = nativeRect.Left / scale,
                            Top = nativeRect.Top / scale,
                            Right = nativeRect.Right / scale,
                            Bottom = nativeRect.Bottom / scale
                        };

                        // Exclude minimized or tiny windows
                        if (rect.Width > 40 && rect.Height > 40)
                        {
                            windows.Add(new WindowInfo
                            {
                                Handle = hWnd,
                                Title = title,
                                Bounds = rect
                            });
                        }
                    }
                }
            }

            return true;
        }, IntPtr.Zero);

        return windows;
    }
}
