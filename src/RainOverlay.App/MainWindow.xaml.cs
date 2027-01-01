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
    private bool checkingUpdates;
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
        controls.PartsCheck.Click += OptionsChanged;
        controls.EquipmentRequested += requested => session.EquipmentRequested = requested;
        controls.LobbyRequested += requested => session.LobbyRequested = requested;
        controls.CompactCheck.Click += OptionsChanged;
        controls.OpacitySlider.ValueChanged += OpacityChanged;
        controls.IntervalBox.SelectionChanged += IntervalChanged;
        controls.CheckUpdatesOnStartup.Click += (_, _) =>
        {
            if (!ready) return;
            settings = settings with { CheckUpdatesOnStartup = controls.CheckUpdatesOnStartup.IsChecked == true };
            Save();
        };
        controls.CheckUpdatesButton.Click += async (_, _) => await CheckForUpdates(true);
        controls.FloatingCheck.Click += FloatingOptionsChanged;
        controls.FloatingXSlider.ValueChanged += FloatingOptionsChanged;
        controls.FloatingYSlider.ValueChanged += FloatingOptionsChanged;
        controls.FloatingSizeSlider.ValueChanged += FloatingOptionsChanged;
        controls.LayoutCheck.Click += LayoutChanged;
        controls.IsVisibleChanged += (_, _) =>
        {
            if (!shuttingDown && !controls.IsVisible && editingLayout) { controls.LayoutCheck.IsChecked = false; SetLayoutEditing(false); }
        };
        Width = settings.CompactCombat ? 320 : 490;
        Left = Math.Clamp(settings.Left, SystemParameters.VirtualScreenLeft,
            Math.Max(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenWidth - Width));
        Top = Math.Clamp(settings.Top, SystemParameters.VirtualScreenTop,
            Math.Max(SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenHeight - 100));
        PartyCheck.IsChecked = settings.ShowParty; DamageCheck.IsChecked = settings.ShowDamage;
        controls.CompactCheck.IsChecked = settings.CompactCombat;
        controls.PartsCheck.IsChecked = settings.ShowMonsterParts;
        OpacitySlider.Value = settings.Opacity;
        IntervalBox.SelectedIndex = settings.Interval >= 100 ? 1 : 0;
        controls.CheckUpdatesOnStartup.IsChecked = settings.CheckUpdatesOnStartup;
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
        _ = CheckStartupCompatibility();
        if (settings.CheckUpdatesOnStartup) _ = CheckForUpdates(false);
    }
    private void SetConnectionValidation(bool validated)
    {
        ConnectButton.Content = validated ? "Connecter au jeu" : "Connexion instable";
        ConnectButton.ToolTip = validated
            ? "Moteur reconnu : connexion autorisée après vérification."
            : "Compatibilité non validée. La connexion reste protégée et peut être refusée.";
    }
    private async Task CheckStartupCompatibility()
    {
        string? result = await Task.Run(GameSession.CheckStartupCompatibility);
        if (shuttingDown) return;
        SetConnectionValidation(result?.Contains("moteur compatible", StringComparison.OrdinalIgnoreCase) == true);
        if (string.IsNullOrWhiteSpace(result)) return;
        Render(OverlaySnapshot.Empty(result));
        if (result.Contains("non reconnu", StringComparison.OrdinalIgnoreCase)
            || result.Contains("échoué", StringComparison.OrdinalIgnoreCase)
            || result.Contains("Plusieurs processus", StringComparison.OrdinalIgnoreCase))
            MessageBox.Show(controls, result, "Compatibilité du jeu", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
    private async Task CheckForUpdates(bool manual)
    {
        if (checkingUpdates || shuttingDown) return;
        checkingUpdates = true;
        controls.CheckUpdatesButton.IsEnabled = false;
        controls.UpdateStatusText.Text = "Recherche des mises à jour…";
        try
        {
            var update = await UpdateService.CheckAsync(stop.Token);
            if (shuttingDown) return;
            controls.UpdateStatusText.Text = update.Message;
            if (!update.Available) return;
            var answer = MessageBox.Show(controls,
                update.Message + "\n\nTélécharger et lancer l'installation maintenant ?",
                "Mise à jour RainOverlay", MessageBoxButton.YesNo, MessageBoxImage.Information);
            if (answer != MessageBoxResult.Yes) return;
            controls.UpdateStatusText.Text = "Téléchargement de l'installateur…";
            await UpdateService.DownloadAndStartInstallerAsync(update, stop.Token);
            Close();
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        catch (Exception ex)
        {
            controls.UpdateStatusText.Text = "Vérification impossible : " + ex.Message;
            if (manual && !shuttingDown)
                MessageBox.Show(controls, ex.Message, "Mise à jour RainOverlay", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            checkingUpdates = false;
            if (!shuttingDown) controls.CheckUpdatesButton.IsEnabled = true;
        }
    }
    private async Task SampleLoop()
    {
        try
        {
            while (!stop.IsCancellationRequested)
            {
                // The session lock also serializes disconnect/close with background reads.
                // Poll retrieves the worker's snapshot, including its final stopped state.
                {
                    int current = generation;
                    var next = await Task.Run(() =>
                    {
                        lock (session)
                        {
                            var data = session.Poll();
                            return (Data: data, Viewport: session.ForegroundViewport());
                        }
                    });
                    if (!stop.IsCancellationRequested && generation == current
                        && (session.Connected || !ReferenceEquals(snapshot, next.Data))) { viewport = next.Viewport; Render(next.Data); }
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
        ConnectButton.Content = "Vérification…";
        int current = ++generation;
        try
        {
            Render(OverlaySnapshot.Empty("Vérification des signatures du moteur…"));
            var next = await Task.Run(() =>
            {
                lock (session) return stop.IsCancellationRequested || generation != current
                    ? OverlaySnapshot.Empty("Connexion annulée.") : session.Connect();
            });
            if (!stop.IsCancellationRequested && generation == current)
            {
                Render(next);
                SetConnectionValidation(session.Connected && !next.Status.StartsWith("VERSION NON VERIFIEE", StringComparison.Ordinal));
            }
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
        controls.UpdateGroup(next);
        controls.UpdateEquipment(next.Equipment, next.PartyEquipment, next.LobbyMembers);
        Width = settings.CompactCombat ? 320 : 490;
        DamageChart.Height = settings.CompactCombat ? 85 : 165;
        GraphPanel.Padding = new Thickness(settings.CompactCombat ? 8 : 12);
        GraphLegend.Visibility = settings.CompactCombat ? Visibility.Collapsed : Visibility.Visible;
        GraphHelp.Visibility = settings.CompactCombat ? Visibility.Collapsed : Visibility.Visible;
        floatingFeed.Observe(next, Environment.TickCount64, settings.ShowFloatingDamage && viewport?.IsForeground == true);
        floatingWindow.Present(viewport, settings);
        GraphPanel.Background = UiTheme.HudBackground(settings.Opacity);
        history.Observe(next, Environment.TickCount64);
        var healthCards = new UIElement?[4];
        foreach (var m in next.Monsters)
        {
            var panel = new StackPanel();
            var name = Label(MonsterNameCatalog.Display(m.Id), 12); name.FontWeight = FontWeights.SemiBold;
            panel.Children.Add(name);
            var hp = Label($"{m.Health:N0} PV" + (m.Maximum.HasValue ? $" / {m.Maximum:N0}" : ""), 27);
            hp.FontWeight = FontWeights.Bold; hp.Foreground = UiTheme.Brush("TextBrush"); panel.Children.Add(hp);
            if (m.Percent is double percent)
            {
                panel.Children.Add(Meter(percent / 100, UiTheme.Brush("HpBrush")));
                var value = Label($"{percent:0.0} %", 11); value.HorizontalAlignment = HorizontalAlignment.Right;
                panel.Children.Add(value);
            }
            if (settings.ShowMonsterParts && m.Parts.Length > 0)
            {
                var parts = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Margin = new Thickness(0, 5, 0, 0) };
                foreach (var part in m.Parts)
                {
                    var line = new DockPanel { Margin = new Thickness(0, 1, 10, 1) };
                    var value = Label($"{part.Current:N0}", 11);
                    value.FontWeight = FontWeights.SemiBold;
                    DockPanel.SetDock(value, Dock.Right); line.Children.Add(value);
                    var partName = Label(part.Name, 11);
                    partName.Foreground = UiTheme.Brush("MutedTextBrush");
                    partName.TextTrimming = TextTrimming.CharacterEllipsis;
                    line.ToolTip = $"{part.Name} : {part.Current:N0} PV lus · maximum indisponible";
                    line.Children.Add(partName); parts.Children.Add(line);
                }
                panel.Children.Add(parts);
            }
            if (settings.ShowDamage && !settings.CompactCombat && m.ObservedLoss > 0)
            {
                var loss = Label($"Perte observée  {m.ObservedLoss:N0} PV" +
                    (m.LastLoss.HasValue ? $"     −{m.LastLoss:N0}" : ""), 11);
                loss.Foreground = UiTheme.Brush("LossBrush"); panel.Children.Add(loss);
            }
            if (m.Slot is >= 0 and < 4) healthCards[m.Slot] = Card(panel, UiTheme.Brush("HpBrush"));
        }
        DamageText.Visibility = CombatHudPolicy.ShowGraph(next, settings.ShowDamage) ? Visibility.Visible : Visibility.Collapsed;
        var effects = new List<string>();
        if (next.TeamEffect is > 0) effects.Add($"DoT/équipe {next.TeamEffect:N0} PV");
        if (next.Unassigned is > 0) effects.Add($"Non attribué {next.Unassigned:N0} PV");
        DamageText.Text = next.ObservedLoss is > 0
            ? $"{CombatHudPolicy.ValidDps(next.ObservedDps):0.#} DPS · {next.ObservedLoss:N0} PV observés" +
              (effects.Count > 0 ? "\n" + string.Join(" · ", effects) : "")
            : "";
        GraphPanel.Visibility = CombatHudPolicy.ShowGraph(next, settings.ShowDamage) && history.Points.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        DamageChart.Update(history.Points);
        GraphLegend.Inlines.Clear();
        GraphLegend.Inlines.Add(new System.Windows.Documents.Run("Total observé (blanc)") { Foreground = UiTheme.Brush("TextBrush") });
        foreach (var player in next.Party.Where(p => p.EstimatedDps is > 0))
            GraphLegend.Inlines.Add(new System.Windows.Documents.Run($" · {PartyName(player)}") { Foreground = DpsChart.Colors[player.Slot] });
        if (next.TeamEffect is > 0)
            GraphLegend.Inlines.Add(new System.Windows.Documents.Run(" · DoT/équipe") { Foreground = UiTheme.Brush("AccentBrush") });
        if (next.Unassigned is > 0)
            GraphLegend.Inlines.Add(new System.Windows.Documents.Run(" · Non attribué") { Foreground = UiTheme.Brush("MutedTextBrush") });
        var partyRows = CombatHudPolicy.PartyRows(next, settings.ShowParty, settings.ShowDamage, settings.CompactCombat);
        PartyPanel.Children.Clear();
        PartyPanel.Visibility = partyRows.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var p in partyRows)
        {
            var panel = new StackPanel();
            panel.Children.Add(Label(PartyName(p), 15));
            panel.Children.Add(Label(p.Human ? "Joueur" : "Compagnon", 11));
            if (p.AttributedLoss is long damage)
                panel.Children.Add(Label($"{damage:N0} dégâts · {p.EstimatedDps ?? 0:N1} DPS", 12));
            PartyPanel.Children.Add(Card(panel, DpsChart.Colors[p.Slot]));
        }
        for (int slot = 0; slot < 4; slot++) hpWindows[slot].Present(healthCards[slot], editingLayout, settings.Opacity, settings.CompactCombat);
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
        settings = settings with { ShowParty = PartyCheck.IsChecked == true, ShowDamage = DamageCheck.IsChecked == true,
            CompactCombat = controls.CompactCheck.IsChecked == true, ShowMonsterParts = controls.PartsCheck.IsChecked == true };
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
