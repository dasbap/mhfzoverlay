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
    private readonly UpgradePlannerView upgrades;
    public event Action<bool>? EquipmentRequested;
    public ControlsWindow()
    {
        InitializeComponent();
        upgrades = new UpgradePlannerView();
        UpgradeHost.Content = upgrades;
        Title = $"RainOverlay {BuildInfo.Version} — Configuration";
        BuildVersionLabel.Text = $"Configuration · {BuildInfo.FullVersion}";
        MenuTabs.SelectionChanged += (_, e) =>
        {
            if (ReferenceEquals(e.Source, MenuTabs))
            {
                upgrades.UpdateEquipment(UpgradeTab.IsSelected && IsVisible ? equipment : null);
                EquipmentRequested?.Invoke((EquipmentTab.IsSelected || UpgradeTab.IsSelected) && IsVisible);
            }
        };
        IsVisibleChanged += (_, _) =>
        {
            upgrades.UpdateEquipment(UpgradeTab.IsSelected && IsVisible ? equipment : null);
            EquipmentRequested?.Invoke((EquipmentTab.IsSelected || UpgradeTab.IsSelected) && IsVisible);
        };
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
        upgrades.UpdateEquipment(UpgradeTab.IsSelected && IsVisible ? current : null);
        if (ReferenceEquals(equipment, current)) return;
        equipment = current;
        var key = current == null ? null : JsonSerializer.Serialize(current);
        if (equipmentKey == key) return;
        equipmentKey = key;
        EquipmentCards.Children.Clear();
        EquipmentEmpty.Visibility = current is { Pieces.Length: > 0 } ? Visibility.Collapsed : Visibility.Visible;
        if (current == null) return;
        EquipmentCards.Children.Add(EquipmentSheet.Create(current));
    }
}
