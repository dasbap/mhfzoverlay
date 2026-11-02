using System.Windows;
using System.Windows.Controls;
using System.Text.Json;
using RainOverlay.Core;

namespace RainOverlay.App;
public partial class ControlsWindow : Window
{
    private bool shutdown;
    private ElementalDefenseRow[] defenseRows = Array.Empty<ElementalDefenseRow>();
    private string? equipmentKey;
    private EquipmentReading? equipment;
    public event Action<bool>? EquipmentRequested;
    public ControlsWindow()
    {
        InitializeComponent();
        Title = $"RainOverlay {BuildInfo.Version} — Configuration";
        BuildVersionLabel.Text = $"Configuration · {BuildInfo.FullVersion}";
        MenuTabs.SelectionChanged += (_, e) =>
        {
            if (ReferenceEquals(e.Source, MenuTabs)) EquipmentRequested?.Invoke(EquipmentTab.IsSelected && IsVisible);
        };
        IsVisibleChanged += (_, _) => EquipmentRequested?.Invoke(EquipmentTab.IsSelected && IsVisible);
        Closing += (_, e) => { if (!shutdown) { e.Cancel = true; Hide(); } };
        StateChanged += (_, _) =>
        {
            if (WindowState == WindowState.Minimized) { Hide(); WindowState = WindowState.Normal; }
        };
    }
    public void UpdateGroup(OverlaySnapshot snapshot)
    {
        var rows = ElementalDefenseTable.From(snapshot);
        if (!defenseRows.SequenceEqual(rows))
        {
            defenseRows = rows;
            GroupDefenseGrid.ItemsSource = rows;
        }
        GroupDefenseGrid.Visibility = rows.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }
    public void Shutdown() { shutdown = true; Close(); }

    public void UpdateEquipment(EquipmentReading? current)
    {
        if (ReferenceEquals(equipment, current)) return;
        equipment = current;
        var key = current == null ? null : JsonSerializer.Serialize(current);
        if (equipmentKey == key) return;
        equipmentKey = key;
        EquipmentCards.Children.Clear();
        EquipmentEmpty.Visibility = current is { Pieces.Length: > 0 } ? Visibility.Collapsed : Visibility.Visible;
        if (current == null) return;
        foreach (var piece in current.Pieces)
        {
            var content = new StackPanel();
            content.Children.Add(new TextBlock { Text = piece.Slot, Foreground = UiTheme.Brush("AccentBrush"), FontSize = 12 });
            content.Children.Add(new TextBlock { Text = piece.Name, FontSize = 16, FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 5, 0, 0) });
            if (piece.Level is int level)
                content.Children.Add(new TextBlock { Text = $"Niveau G {level}", Margin = new Thickness(0, 6, 0, 0) });
            foreach (var decoration in piece.Decorations)
                content.Children.Add(new TextBlock { Text = $"Décoration {decoration.Slot} · {decoration.Name}",
                    TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 7, 0, 0) });
            foreach (var sigil in piece.Sigils)
            {
                content.Children.Add(new TextBlock { Text = $"Sigil {sigil.Index}", FontWeight = FontWeights.SemiBold,
                    Foreground = UiTheme.Brush("SecondaryTextBrush"), Margin = new Thickness(0, 10, 0, 0) });
                foreach (var effect in sigil.Effects)
                    content.Children.Add(new TextBlock { Text = $"{effect.Name} {effect.Value:+0;-0;0}",
                        TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });
            }
            EquipmentCards.Children.Add(new Border { Style = (Style)FindResource("Section"), Child = content });
        }
    }
}
