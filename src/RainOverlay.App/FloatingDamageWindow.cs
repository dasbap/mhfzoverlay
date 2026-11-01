using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using RainOverlay.Core;

namespace RainOverlay.App;

/// <summary>Small topmost surface. Input passes to the game; never takes focus.</summary>
internal sealed class FloatingDamageWindow : Window
{
    private readonly FloatingDamageFeed feed;
    private readonly DamageLayer layer;
    private readonly DispatcherTimer timer;
    private GameViewport? viewport;
    private Settings settings = new();

    public FloatingDamageWindow(FloatingDamageFeed feed)
    {
        this.feed = feed;
        Width = 210; Height = 160;
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true; Background = Brushes.Transparent;
        Topmost = true; ShowActivated = false; ShowInTaskbar = false; Focusable = false;
        IsHitTestVisible = false;
        layer = new DamageLayer(); Content = layer;
        SourceInitialized += (_, _) =>
        {
            // This handle belongs exclusively to THIS WPF window, never to the game.
            IntPtr ownWindow = new WindowInteropHelper(this).Handle;
            const int extendedStyle = -20, transparent = 0x20, toolWindow = 0x80, noActivate = 0x08000000;
            int style = GetWindowLong(ownWindow, extendedStyle);
            Marshal.SetLastPInvokeError(0);
            int oldStyle = SetWindowLong(ownWindow, extendedStyle, style | transparent | toolWindow | noActivate);
            int error = Marshal.GetLastPInvokeError();
            if (oldStyle == 0 && error != 0) throw new Win32Exception(error);
        };
        timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) };
        timer.Tick += (_, _) => Frame();
        Closed += (_, _) => { timer.Stop(); feed.Clear(); };
    }
    public void Present(GameViewport? target, Settings configuration)
    {
        viewport = target; settings = configuration;
        if (target == null || !configuration.ShowFloatingDamage || !target.IsForeground || feed.Visible(Environment.TickCount64).Count == 0)
        { Clear(); return; }
        // Convert native screen pixels into WPF units using our own window's DPI.
        new WindowInteropHelper(this).EnsureHandle();
        var transform = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
        var topLeft = transform.Transform(new Point(target.Left, target.Top));
        var bottomRight = transform.Transform(new Point(target.Left + target.Width, target.Top + target.Height));
        if (bottomRight.X - topLeft.X < Width || bottomRight.Y - topLeft.Y < Height)
        { feed.Clear(); Clear(); return; }
        double availableWidth = Math.Max(0, bottomRight.X - topLeft.X - Width);
        double availableHeight = Math.Max(0, bottomRight.Y - topLeft.Y - Height);
        Left = topLeft.X + availableWidth * configuration.FloatingX;
        Top = topLeft.Y + availableHeight * configuration.FloatingY;
        // Keep glyphs opaque. Only their short exit animation fades them.
        Opacity = 1;
        if (!IsVisible) Show();
        timer.Start(); Frame();
    }
    private void Frame()
    {
        var visible = feed.Visible(Environment.TickCount64);
        if (viewport == null || !viewport.IsForeground) { feed.Clear(); Clear(); return; }
        if (visible.Count == 0) { Clear(); return; }
        layer.Update(visible, settings.FloatingFontSize, Environment.TickCount64);
    }
    public void Clear()
    {
        timer.Stop();
        if (IsVisible) Hide();
        layer.Update(Array.Empty<FloatingDamage>(), settings.FloatingFontSize, Environment.TickCount64);
        // Keep baselines when animations finish, avoiding skipped/doubled next hits.
    }
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr ownWindow, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr ownWindow, int index, int style);

    private sealed class DamageLayer : FrameworkElement
    {
        private IReadOnlyList<FloatingDamage> values = Array.Empty<FloatingDamage>();
        private double fontSize;
        private long now;
        public void Update(IReadOnlyList<FloatingDamage> points, double size, long time)
        { values = points; fontSize = size; now = time; InvalidateVisual(); }
        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            for (int i = 0; i < values.Count; i++)
            {
                var damage = values[i];
                double age = Math.Clamp((now - damage.CreatedAt) / (double)FloatingDamageFeed.Lifetime, 0, 1);
                double opacity = age < .6 ? 1 : (1 - age) / .4;
                dc.PushOpacity(opacity);
                double top = 16 + i * 46 - age * 12;
                var text = new FormattedText($"−{damage.Amount:N0}", CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                    new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                    fontSize, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
                var origin = new Point(Math.Max(3, (ActualWidth - text.Width) / 2), top);
                dc.DrawGeometry(Brushes.White, new Pen(new SolidColorBrush(Color.FromArgb(220, 10, 12, 16)), 2), text.BuildGeometry(origin));
                var caption = new FormattedText($"PV observés · M{damage.MonsterId}", CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight, new Typeface("Segoe UI"), 10, Brushes.LightGray,
                    VisualTreeHelper.GetDpi(this).PixelsPerDip);
                dc.DrawGeometry(Brushes.White, new Pen(Brushes.Black, 1.5), caption.BuildGeometry(
                    new Point(Math.Max(3, (ActualWidth - caption.Width) / 2), top + fontSize + 2)));
                dc.Pop();
            }
        }
    }
}
