using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace RainOverlay.App;
internal static class WindowInput
{
    public static void Configure(Window window, bool interactive)
    {
        // A WPF Window object can only supply a native handle owned by this application.
        IntPtr ownWindow = new WindowInteropHelper(window).Handle;
        if (ownWindow == IntPtr.Zero) throw new InvalidOperationException("Window is not initialized.");
        const int extendedStyle = -20, transparent = 0x20, toolWindow = 0x80, noActivate = 0x08000000;
        int style = GetWindowLong(ownWindow, extendedStyle) | toolWindow;
        int desiredStyle = interactive ? style & ~(transparent | noActivate) : style | transparent | noActivate;
        Marshal.SetLastPInvokeError(0);
        int oldStyle = SetWindowLong(ownWindow, extendedStyle, desiredStyle);
        int error = Marshal.GetLastPInvokeError();
        if (oldStyle == 0 && error != 0) throw new Win32Exception(error);
        window.IsHitTestVisible = interactive;
    }
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr ownWindow, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr ownWindow, int index, int style);
}
