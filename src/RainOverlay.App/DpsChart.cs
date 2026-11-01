using System.Globalization;
using System.Windows;
using System.Windows.Media;
using RainOverlay.Core;

namespace RainOverlay.App;

/// <summary>Lightweight WPF drawing; no chart package, timer, or memory access.</summary>
public sealed class DpsChart : FrameworkElement
{
    private IReadOnlyList<DpsPoint> points = Array.Empty<DpsPoint>();
    public static readonly Brush[] Colors = { UiTheme.Brush("Player1Brush"), UiTheme.Brush("Player2Brush"), UiTheme.Brush("Player3Brush"), UiTheme.Brush("Player4Brush") };
    public void Update(IReadOnlyList<DpsPoint> values) { points = values; InvalidateVisual(); }
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        if (ActualWidth < 100 || ActualHeight < 60) return;
        var plot = new Rect(46, 8, ActualWidth - 54, ActualHeight - 34);
        if (points.Count == 0) return;
        double max = points.SelectMany(p => p.Players.Append(p.Total)).Where(v => v.HasValue).Max(v => v!.Value);
        // Empty vertical range is a drawing scale only, never a fabricated DPS sample.
        double scale = max > 0 ? max * 1.1 : 1;
        for (int i = 0; i <= 2; i++)
        {
            double y = plot.Bottom - plot.Height * i / 2;
            dc.DrawLine(new Pen(UiTheme.Brush("BorderBrush"), .5), new Point(plot.Left, y), new Point(plot.Right, y));
            Text(dc, (scale * i / 2).ToString("0.#", CultureInfo.CurrentCulture), 0, y - 7);
        }
        Text(dc, "−60 s", plot.Left, plot.Bottom + 5);
        Text(dc, "maintenant", Math.Max(plot.Left, plot.Right - 65), plot.Bottom + 5);
        long end = points[^1].Milliseconds;
        DrawSeries(dc, plot, scale, end, p => p.Total, UiTheme.Brush("TextBrush"), false);
        for (int player = 0; player < 4; player++)
        {
            int slot = player;
            DrawSeries(dc, plot, scale, end, p => p.Players[slot], Colors[slot], true);
        }
    }
    private void DrawSeries(DrawingContext dc, Rect plot, double scale, long end,
        Func<DpsPoint, double?> select, Brush brush, bool estimated)
    {
        var pen = new Pen(brush, estimated ? 1.4 : 2);
        if (estimated) pen.DashStyle = DashStyles.Dash;
        Point? previous = null;
        long lastTime = 0;
        var segment = new List<Point>();
        void Fill()
        {
            if (!estimated || segment.Count < 2 || brush is not SolidColorBrush solid) { segment.Clear(); return; }
            var geometry = new StreamGeometry();
            using (var drawing = geometry.Open())
            {
                drawing.BeginFigure(new Point(segment[0].X, plot.Bottom), true, true);
                drawing.PolyLineTo(segment, true, false);
                drawing.LineTo(new Point(segment[^1].X, plot.Bottom), true, false);
            }
            var top = Color.FromArgb(40, solid.Color.R, solid.Color.G, solid.Color.B);
            var bottom = Color.FromArgb(0, solid.Color.R, solid.Color.G, solid.Color.B);
            dc.DrawGeometry(new LinearGradientBrush(top, bottom, 90), null, geometry);
            segment.Clear();
        }
        foreach (var sample in points)
        {
            double? value = select(sample);
            if (!value.HasValue) { Fill(); previous = null; continue; }
            var point = new Point(plot.Right - (end - sample.Milliseconds) * plot.Width / DpsHistory.Duration,
                plot.Bottom - value.Value * plot.Height / scale);
            if (previous.HasValue && sample.Milliseconds - lastTime <= 1000)
                dc.DrawLine(pen, previous.Value, point);
            else { Fill(); dc.DrawEllipse(brush, null, point, 2, 2); }
            segment.Add(point);
            previous = point; lastTime = sample.Milliseconds;
        }
        Fill();
    }
    private void Text(DrawingContext dc, string text, double x, double y)
        => dc.DrawText(new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface("Segoe UI"), 11, UiTheme.Brush("MutedTextBrush"), VisualTreeHelper.GetDpi(this).PixelsPerDip), new Point(x, y));
}
