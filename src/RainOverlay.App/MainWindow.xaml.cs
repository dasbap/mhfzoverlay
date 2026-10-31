using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using RainOverlay.Core;

namespace RainOverlay.App;
public partial class MainWindow : Window
{
    private readonly GameSession session = new();
    private readonly CancellationTokenSource stop = new();
    private Settings settings = Settings.Load();
    private bool ready;
    private int generation;
    private OverlaySnapshot snapshot = OverlaySnapshot.Empty("Lecture arrêtée. Aucune connexion automatique.");
    public MainWindow()
    {
        InitializeComponent();
        Left = Math.Clamp(settings.Left, SystemParameters.VirtualScreenLeft,
            Math.Max(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenWidth - Width));
        Top = Math.Clamp(settings.Top, SystemParameters.VirtualScreenTop,
            Math.Max(SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenHeight - 100));
        PartyCheck.IsChecked = settings.ShowParty; DamageCheck.IsChecked = settings.ShowDamage;
        OpacitySlider.Value = settings.Opacity; Opacity = settings.Opacity;
        IntervalBox.SelectedIndex = settings.Interval >= 100 ? 1 : 0;
        ready = true;
        Render(snapshot);
        Closed += (_, _) => { generation++; stop.Cancel(); lock (session) session.Dispose(); Save(); };
        _ = SampleLoop();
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
                    var next = await Task.Run(() => { lock (session) return session.Connected ? session.Poll() : snapshot; });
                    if (!stop.IsCancellationRequested && generation == current) Render(next);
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
        MonsterPanel.Children.Clear();
        if (next.Monsters.Length == 0) MonsterPanel.Children.Add(Label("Monstre — PV indisponibles"));
        foreach (var m in next.Monsters)
        {
            string percent = m.Percent.HasValue ? $" · {m.Percent:0.0} %" : " · maximum inconnu";
            var panel = new StackPanel();
            panel.Children.Add(Label($"Monstre #{m.Id} · emplacement {m.Slot + 1}", 16));
            panel.Children.Add(Label($"{m.Health:N0} PV{percent}", 22));
            panel.Children.Add(Label("Statut : indisponible"));
            if (settings.ShowDamage)
                panel.Children.Add(Label($"Perte observée : {m.ObservedLoss:N0} PV" +
                    (m.LastLoss.HasValue ? $" · −{m.LastLoss:N0} PV" : "")));
            MonsterPanel.Children.Add(new Border { Child = panel, BorderBrush = Brushes.SlateGray,
                BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(0, 8, 0, 8) });
        }
        DamageText.Visibility = settings.ShowDamage ? Visibility.Visible : Visibility.Collapsed;
        DamageText.Text = next.ObservedLoss.HasValue
            ? $"Total observé : {next.ObservedLoss:N0} PV · DPS observé (5 s) : {next.ObservedDps:0.0} PV/s\n" +
              $"Non attribué / collectif : {next.Unassigned:N0} PV · depuis la connexion, historique partiel."
            : "Dégâts / DPS : indisponibles";
        PartyPanel.Children.Clear(); PartyPanel.Visibility = settings.ShowParty ? Visibility.Visible : Visibility.Collapsed;
        PartyPanel.Children.Add(Label("GROUPE / COMPAGNONS", 14));
        foreach (var p in next.Party)
        {
            string damage = settings.ShowDamage ? (p.AttributedLoss.HasValue
                ? $"\nAttribution estimée : {p.AttributedLoss:N0} PV · DPS ≈ {p.EstimatedDps:0.0}"
                : "\nDégâts / DPS individuels : indisponibles") : "";
            string resistance = p.Resistances == null ? "Résistances : indisponibles"
                : "Résistances feu/eau/foudre/glace/dragon : " + string.Join(" / ", p.Resistances.Select(x => x.ToString("0.#")));
            PartyPanel.Children.Add(Label($"{p.Slot + 1}. {p.Name} · {(p.Human ? "joueur" : "compagnon")}\n{resistance}{damage}"));
        }
        if (next.Party.Length == 0) PartyPanel.Children.Add(Label("Membres indisponibles"));
    }
    private static TextBlock Label(string text, double size = 12) => new()
    { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 3) };
    private void DragHeader(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is System.Windows.Controls.Primitives.ButtonBase) return;
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }
    private void CloseClicked(object sender, RoutedEventArgs e) => Close();
    private void MenuClicked(object sender, RoutedEventArgs e) => MenuPanel.IsExpanded = !MenuPanel.IsExpanded;
    private void OptionsChanged(object sender, RoutedEventArgs e)
    {
        if (!ready) return;
        settings = settings with { ShowParty = PartyCheck.IsChecked == true, ShowDamage = DamageCheck.IsChecked == true };
        Render(snapshot); Save();
    }
    private void OpacityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!ready) return;
        settings = settings with { Opacity = OpacitySlider.Value }; Opacity = settings.Opacity; Save();
    }
    private void IntervalChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ready) return;
        settings = settings with { Interval = IntervalBox.SelectedIndex == 1 ? 100 : 50 }; Save();
    }
    private void Save()
    {
        settings = settings with { Left = Left, Top = Top };
        try { settings.Save(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { StatusText.Text = "Paramètres non enregistrés : " + ex.Message; }
    }
}
