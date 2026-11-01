using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using RainOverlay.Core;

namespace RainOverlay.App;
public partial class MainWindow : Window
{
    private readonly ControlsWindow controls = new();
    private readonly DpsHistory history = new();
    private readonly FloatingDamageFeed floatingFeed = new();
    private readonly FloatingDamageWindow floatingWindow;
    private readonly HpWidgetWindow[] hpWindows;
    private TrayMenu? tray;
    private bool editingLayout;
    private bool shuttingDown;
    private bool presentationReady;
    private GameViewport? viewport;
    private Button ConnectButton => controls.ConnectButton;
    private CheckBox PartyCheck => controls.PartyCheck;
    private CheckBox DamageCheck => controls.DamageCheck;
    private Slider OpacitySlider => controls.OpacitySlider;
    private ComboBox IntervalBox => controls.IntervalBox;
    private TextBlock StatusText => controls.StatusText;
    private readonly GameSession session = new();
    private readonly CancellationTokenSource stop = new();
    private Settings settings = Settings.Load();
    private bool ready;
    private int generation;
    private OverlaySnapshot snapshot = OverlaySnapshot.Empty("Lecture arrêtée. Aucune connexion automatique.");
    public MainWindow()
    {
        InitializeComponent();
        Title = $"RainOverlay {BuildInfo.Version}";
        floatingWindow = new FloatingDamageWindow(floatingFeed);
        hpWindows = Enumerable.Range(0, 4).Select(i => new HpWidgetWindow(i, settings.MonsterPositions![i], HpMoved)).ToArray();
        SourceInitialized += (_, _) => WindowInput.Configure(this, false);
        // WPF rejects an Owner whose native window has not yet been shown.
        // Loaded occurs after the main window has a valid presentation source.
        Loaded += AttachOwnedWindows;
        controls.ConnectButton.Click += ConnectClicked;
        controls.StopButton.Click += StopClicked;
        controls.IncompatibilityButton.Click += IncompatibilityClicked;
        controls.PartyCheck.Click += OptionsChanged;
        controls.DamageCheck.Click += OptionsChanged;
        controls.OpacitySlider.ValueChanged += OpacityChanged;
        controls.IntervalBox.SelectionChanged += IntervalChanged;
        controls.FloatingCheck.Click += FloatingOptionsChanged;
        controls.FloatingXSlider.ValueChanged += FloatingOptionsChanged;
        controls.FloatingYSlider.ValueChanged += FloatingOptionsChanged;
        controls.FloatingSizeSlider.ValueChanged += FloatingOptionsChanged;
        controls.LayoutCheck.Click += LayoutChanged;
        controls.IsVisibleChanged += (_, _) =>
        {
            if (!shuttingDown && !controls.IsVisible && editingLayout) { controls.LayoutCheck.IsChecked = false; SetLayoutEditing(false); }
        };
        Left = Math.Clamp(settings.Left, SystemParameters.VirtualScreenLeft,
            Math.Max(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenWidth - Width));
        Top = Math.Clamp(settings.Top, SystemParameters.VirtualScreenTop,
            Math.Max(SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenHeight - 100));
        PartyCheck.IsChecked = settings.ShowParty; DamageCheck.IsChecked = settings.ShowDamage;
        OpacitySlider.Value = settings.Opacity;
        IntervalBox.SelectedIndex = settings.Interval >= 100 ? 1 : 0;
        controls.FloatingCheck.IsChecked = settings.ShowFloatingDamage;
        controls.FloatingXSlider.Value = settings.FloatingX;
        controls.FloatingYSlider.Value = settings.FloatingY;
        controls.FloatingSizeSlider.Value = settings.FloatingFontSize;
        ready = true;
        Render(snapshot);
        Closing += (_, _) => shuttingDown = true;
        Closed += (_, _) =>
        {
            generation++; stop.Cancel(); lock (session) session.Dispose(); floatingWindow.Close();
            foreach (var widget in hpWindows) widget.Close();
            Save(); tray?.Dispose(); controls.Shutdown();
        };
        _ = SampleLoop();
    }
    private void AttachOwnedWindows(object sender, RoutedEventArgs e)
    {
        Loaded -= AttachOwnedWindows;
        controls.Owner = this;
        floatingWindow.Owner = this;
        foreach (var widget in hpWindows) widget.Owner = this;
        presentationReady = true;
        tray = new TrayMenu(() => Dispatcher.Invoke(OpenMenu), () => Dispatcher.Invoke(() =>
        {
            OpenMenu(); controls.LayoutCheck.IsChecked = true; SetLayoutEditing(true);
        }), () => Dispatcher.Invoke(Close));
        UpdateHudVisibility();
        OpenMenu();
    }
    private async Task SampleLoop()
    {
        try
        {
            while (!stop.IsCancellationRequested)
            {
                // The session lock also serializes disconnect/close with background reads.
                if (session.Connected)
                {
                    int current = generation;
                    var next = await Task.Run(() =>
                    {
                        lock (session)
                        {
                            var data = session.Connected ? session.Poll() : snapshot;
                            return (Data: data, Viewport: session.ForegroundViewport());
                        }
                    });
                    if (!stop.IsCancellationRequested && generation == current) { viewport = next.Viewport; Render(next.Data); }
                }
                await Task.Delay(settings.Interval, stop.Token);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            lock (session) session.Dispose();
            if (!stop.IsCancellationRequested) Render(OverlaySnapshot.Empty("Lecture arrêtée après erreur : " + ex.Message));
        }
    }
    private async void ConnectClicked(object sender, RoutedEventArgs e)
    {
        ConnectButton.IsEnabled = false;
        int current = ++generation;
        try
        {
            Render(OverlaySnapshot.Empty("Vérification des signatures du moteur…"));
            var next = await Task.Run(() =>
            {
                lock (session) return stop.IsCancellationRequested || generation != current
                    ? OverlaySnapshot.Empty("Connexion annulée.") : session.Connect();
            });
            if (!stop.IsCancellationRequested && generation == current) Render(next);
        }
        finally { ConnectButton.IsEnabled = true; }
    }
    private void StopClicked(object sender, RoutedEventArgs e)
    {
        generation++;
        lock (session) session.Dispose();
        Render(OverlaySnapshot.Empty("Lecture arrêtée."));
    }
    private void IncompatibilityClicked(object sender, RoutedEventArgs e)
    {
        generation++;
        lock (session) session.Dispose();
        Render(OverlaySnapshot.Empty("Incompatibilité signalée. Lecture arrêtée. Aucun contournement."));
        try
        {
            string folder = Path.GetDirectoryName(Settings.FilePath)!;
            Directory.CreateDirectory(folder);
            File.AppendAllText(Path.Combine(folder, "compatibility.log"),
                $"{DateTimeOffset.Now:O} Incompatibilité signalée manuellement. Aucun diagnostic automatique de Rain.\n");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { StatusText.Text += " Journal indisponible : " + ex.Message; }
    }
    private void Render(OverlaySnapshot next)
    {
        snapshot = next; StatusText.Text = next.Status;
        floatingFeed.Observe(next, Environment.TickCount64, settings.ShowFloatingDamage && viewport?.IsForeground == true);
        floatingWindow.Present(viewport, settings);
        GraphPanel.Background = UiTheme.HudBackground(settings.Opacity);
        history.Observe(next, Environment.TickCount64);
        var healthCards = new UIElement?[4];
        foreach (var m in next.Monsters)
        {
            var panel = new StackPanel();
            var header = new DockPanel();
            var slot = Label($"#{m.Slot + 1:00}", 11); slot.Foreground = UiTheme.Brush("MutedTextBrush");
            DockPanel.SetDock(slot, Dock.Right); header.Children.Add(slot);
            var name = Label($"MONSTRE {m.Id}", 13); name.FontWeight = FontWeights.SemiBold;
            header.Children.Add(name); panel.Children.Add(header);
            var hp = Label($"{m.Health:N0} PV" + (m.Maximum.HasValue ? $" / {m.Maximum:N0}" : ""), 27);
            hp.FontWeight = FontWeights.Bold; hp.Foreground = UiTheme.Brush("TextBrush"); panel.Children.Add(hp);
            if (m.Percent is double percent)
            {
                panel.Children.Add(Meter(percent / 100, UiTheme.Brush("HpBrush")));
                var value = Label($"{percent:0.0} %", 11); value.HorizontalAlignment = HorizontalAlignment.Right;
                panel.Children.Add(value);
            }
            if (settings.ShowDamage)
            {
                var loss = Label($"Perte observée  {m.ObservedLoss:N0} PV" +
                    (m.LastLoss.HasValue ? $"     −{m.LastLoss:N0}" : ""), 11);
                loss.Foreground = UiTheme.Brush("LossBrush"); panel.Children.Add(loss);
            }
            if (m.Slot is >= 0 and < 4) healthCards[m.Slot] = Card(panel, UiTheme.Brush("HpBrush"));
        }
        DamageText.Visibility = settings.ShowDamage && next.ObservedLoss.HasValue ? Visibility.Visible : Visibility.Collapsed;
        DamageText.Text = next.ObservedLoss.HasValue
            ? $"{next.ObservedLoss:N0} PV observés" +
              (next.ObservedDps.HasValue ? $"     {next.ObservedDps:0.0} DPS" : "") +
              (next.Unassigned.HasValue ? $"\nNon attribué / collectif  {next.Unassigned:N0} PV" : "")
            : "";
        GraphPanel.Visibility = settings.ShowDamage && history.Points.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        DamageChart.Update(history.Points);
        GraphLegend.Inlines.Clear();
        GraphLegend.Inlines.Add(new System.Windows.Documents.Run("Total observé (blanc)") { Foreground = UiTheme.Brush("TextBrush") });
        foreach (var p in next.Party.Where(p => p.Slot is >= 0 and < 4 && p.EstimatedDps.HasValue))
            GraphLegend.Inlines.Add(new System.Windows.Documents.Run($"  · {PartyName(p)} ≈") { Foreground = DpsChart.Colors[p.Slot] });
        PartyPanel.Children.Clear(); PartyPanel.Visibility = settings.ShowParty && next.Party.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var p in next.Party)
        {
            var color = DpsChart.Colors[p.Slot];
            var panel = new StackPanel();
            var row = new DockPanel();
            if (settings.ShowDamage && p.EstimatedDps.HasValue)
            {
                var rate = Label($"DPS ≈ {p.EstimatedDps:0.0}", 15); rate.FontWeight = FontWeights.SemiBold;
                rate.Foreground = color; DockPanel.SetDock(rate, Dock.Right); row.Children.Add(rate);
            }
            row.Children.Add(Label(PartyName(p), 15)); panel.Children.Add(row);
            var subtitle = Label($"{(p.Human ? "Joueur" : "Compagnon")} · emplacement {p.Slot + 1}" +
                (settings.ShowDamage && p.AttributedLoss.HasValue ? $"     ≈ {p.AttributedLoss:N0} PV attribués" : ""), 11);
            subtitle.Foreground = UiTheme.Brush("MutedTextBrush"); panel.Children.Add(subtitle);
            if (settings.ShowDamage && p.AttributedLoss is long damage && next.ObservedLoss is > 0 && damage <= next.ObservedLoss)
                panel.Children.Add(Meter((double)damage / next.ObservedLoss.Value, color));
            if (p.Resistances != null)
                panel.Children.Add(Label("Feu / eau / foudre / glace / dragon  " + string.Join(" / ", p.Resistances.Select(x => x.ToString("0.#"))), 10));
            PartyPanel.Children.Add(Card(panel, color));
        }
        for (int slot = 0; slot < 4; slot++) hpWindows[slot].Present(healthCards[slot], editingLayout, settings.Opacity);
        if (presentationReady) UpdateHudVisibility();
    }
    private void UpdateHudVisibility()
    {
        bool hasData = GraphPanel.Visibility == Visibility.Visible || PartyPanel.Visibility == Visibility.Visible;
        if (hasData && !IsVisible) Show();
        else if (!hasData && IsVisible) Hide();
    }
    private void HpMoved(int slot, WidgetPosition position)
    {
        var positions = (WidgetPosition[])settings.MonsterPositions!.Clone();
        positions[slot] = position;
        settings = settings with { MonsterPositions = positions };
        controls.LayoutSaveText.Text = Save() ? $"Position PV {slot + 1} enregistrée." : "Position non enregistrée : vérifier le message dans Général.";
    }
    private void LayoutChanged(object sender, RoutedEventArgs e) => SetLayoutEditing(controls.LayoutCheck.IsChecked == true);
    private void SetLayoutEditing(bool edit)
    {
        editingLayout = edit;
        if (new System.Windows.Interop.WindowInteropHelper(this).Handle != IntPtr.Zero) WindowInput.Configure(this, edit);
        Render(snapshot);
    }
    private void OpenMenu()
    {
        if (!controls.IsVisible) controls.Show();
        controls.WindowState = WindowState.Normal;
        controls.Activate();
    }
    private static string PartyName(PartyReading party) => party.Name.EndsWith("(nom indisponible)", StringComparison.Ordinal)
        ? $"Emplacement {party.Slot + 1}" : party.Name;
    private Border Card(UIElement content, Brush accent) => new()
    {
        Background = UiTheme.HudBackground(settings.Opacity), BorderBrush = accent,
        BorderThickness = new Thickness(3, 0, 0, 0), CornerRadius = new CornerRadius(3),
        Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(0, 0, 0, 7), Child = content
    };
    private static Border Meter(double ratio, Brush brush)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(ratio, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - ratio, GridUnitType.Star) });
        grid.Children.Add(new Border { Background = brush });
        return new Border { Height = 4, Background = UiTheme.Brush("ControlBrush"),
            Margin = new Thickness(0, 5, 0, 2), Child = grid };
    }
    private static TextBlock Label(string text, double size = 12) => new()
    { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 3) };
    private void DragHeader(object sender, MouseButtonEventArgs e)
    {
        if (!editingLayout) return;
        if (e.OriginalSource is System.Windows.Controls.Primitives.ButtonBase) return;
        if (e.LeftButton == MouseButtonState.Pressed) { DragMove(); Save(); }
    }
    private void CloseClicked(object sender, RoutedEventArgs e) => Close();
    private void MenuClicked(object sender, RoutedEventArgs e)
    {
        if (controls.IsVisible) controls.Hide();
        else { controls.Show(); controls.Activate(); }
    }
    private void OptionsChanged(object sender, RoutedEventArgs e)
    {
        if (!ready) return;
        settings = settings with { ShowParty = PartyCheck.IsChecked == true, ShowDamage = DamageCheck.IsChecked == true };
        Render(snapshot); Save();
    }
    private void OpacityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!ready) return;
        settings = settings with { Opacity = OpacitySlider.Value }; Render(snapshot); Save();
    }
    private void FloatingOptionsChanged(object sender, RoutedEventArgs e)
    {
        if (!ready) return;
        settings = settings with { ShowFloatingDamage = controls.FloatingCheck.IsChecked == true,
            FloatingX = controls.FloatingXSlider.Value, FloatingY = controls.FloatingYSlider.Value,
            FloatingFontSize = controls.FloatingSizeSlider.Value };
        floatingFeed.Clear(); floatingWindow.Clear(); Save();
    }
    private void IntervalChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ready) return;
        settings = settings with { Interval = IntervalBox.SelectedIndex == 1 ? 100 : 50 }; Save();
    }
    private bool Save()
    {
        settings = settings with { Left = Left, Top = Top };
        try { settings.Save(BuildInfo.Version); return true; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { StatusText.Text = "Paramètres non enregistrés : " + ex.Message; return false; }
    }
}
