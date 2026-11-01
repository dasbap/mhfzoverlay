using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;

namespace RainOverlay.App;
internal sealed class HpWidgetWindow : Window
{
    private readonly int slot;
    private readonly Action<int, WidgetPosition> moved;
    private readonly Border frame = new();
    private bool editing;
    private bool dragging;
    public HpWidgetWindow(int slot, WidgetPosition position, Action<int, WidgetPosition> moved)
    {
        this.slot = slot; this.moved = moved;
        Title = $"RainOverlay — PV {slot + 1}";
        Width = 350; SizeToContent = SizeToContent.Height; MinHeight = 60;
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true; Background = System.Windows.Media.Brushes.Transparent;
        Foreground = UiTheme.Brush("TextBrush"); Topmost = true; ShowActivated = false; ShowInTaskbar = false;
        Content = frame;
        Place(position);
        SourceInitialized += (_, _) => WindowInput.Configure(this, editing);
        LocationChanged += (_, _) => { if (editing && !dragging) moved(slot, new WidgetPosition(Left, Top)); };
        MouseLeftButtonDown += (_, e) =>
        {
            if (!editing || e.LeftButton != MouseButtonState.Pressed) return;
            dragging = true;
            try { DragMove(); } finally { dragging = false; }
            moved(slot, new WidgetPosition(Left, Top));
            e.Handled = true;
        };
    }
    public void Place(WidgetPosition position)
    {
        Left = Math.Clamp(position.Left, SystemParameters.VirtualScreenLeft,
            Math.Max(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - Width));
        Top = Math.Clamp(position.Top, SystemParameters.VirtualScreenTop,
            Math.Max(SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 130));
    }
    public void Present(UIElement? content, bool edit, double opacity, bool compact)
    {
        Width = compact ? 260 : 350;
        if (editing != edit)
        {
            editing = edit;
            if (new WindowInteropHelper(this).Handle != IntPtr.Zero) WindowInput.Configure(this, edit);
        }
        Cursor = edit ? Cursors.SizeAll : Cursors.Arrow;
        if (content == null && !edit) { frame.Child = null; if (IsVisible) Hide(); return; }
        frame.BorderBrush = edit ? UiTheme.Brush("AccentBrush") : System.Windows.Media.Brushes.Transparent;
        frame.BorderThickness = new Thickness(edit ? 2 : 0);
        frame.CornerRadius = new CornerRadius(4);
        var stack = new StackPanel();
        if (edit)
        {
            stack.Children.Add(new TextBlock { Text = $"PV {slot + 1} · glisser pour déplacer", Margin = new Thickness(10),
                Foreground = UiTheme.Brush("AccentBrush"), FontSize = 13 });
        }
        if (content != null) stack.Children.Add(content);
        frame.Background = edit ? UiTheme.HudBackground(opacity) : System.Windows.Media.Brushes.Transparent;
        frame.Child = stack;
        if (!IsVisible) Show();
    }
}
