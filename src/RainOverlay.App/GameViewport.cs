using System.Runtime.InteropServices;

namespace RainOverlay.App;

internal sealed record GameViewport(IntPtr Handle, double Left, double Top, double Width, double Height)
{
    // Window queries only. No hook and no change to the game's window.
    public static GameViewport? Read(int processId)
    {
        IntPtr handle = GetForegroundWindow();
        if (handle == IntPtr.Zero || GetWindowThreadProcessId(handle, out uint owner) == 0 || owner != processId
            || !GetClientRect(handle, out var rect) || rect.Right <= 0 || rect.Bottom <= 0) return null;
        var origin = new NativePoint();
        if (!ClientToScreen(handle, ref origin)) return null;
        return new(handle, origin.X, origin.Y, rect.Right, rect.Bottom);
    }
    public bool IsForeground => GetForegroundWindow() == Handle;
    [StructLayout(LayoutKind.Sequential)] private struct NativePoint { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr window, out NativeRect rect);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr window, ref NativePoint point);
}
