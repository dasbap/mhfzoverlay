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
    private string? partyEquipmentKey;
    private string? equipmentSelectorKey;
    private EquipmentReading? equipment;
    private PartyEquipmentReading[] partyEquipment = Array.Empty<PartyEquipmentReading>();
    private LobbyMemberReading[] lobbyMembers = Array.Empty<LobbyMemberReading>();
    private string? selectedPlayerName;
    private readonly UpgradePlannerView upgrades;
    public event Action<bool>? EquipmentRequested;
    public event Action<bool>? LobbyRequested;
    private string? lobbyKey;
    public ControlsWindow()
    {
        InitializeComponent();
        upgrades = new UpgradePlannerView();
        UpgradeHost.Content = upgrades;
        Title = $"RainOverlay {BuildInfo.Version} â€” Configuration";
        BuildVersionLabel.Text = $"Configuration Â· {BuildInfo.FullVersion}";
        MenuTabs.SelectionChanged += (_, e) =>
        {
            if (ReferenceEquals(e.Source, MenuTabs))
            {
                upgrades.UpdateEquipment(UpgradeTab.IsSelected && IsVisible ? SelectedEquipment() : null);
                EquipmentRequested?.Invoke((EquipmentTab.IsSelected || UpgradeTab.IsSelected || GroupTab.IsSelected) && IsVisible);
                LobbyRequested?.Invoke((LobbyTab.IsSelected || EquipmentTab.IsSelected) && IsVisible);
            }
        };
        IsVisibleChanged += (_, _) =>
        {
            upgrades.UpdateEquipment(UpgradeTab.IsSelected && IsVisible ? SelectedEquipment() : null);
            EquipmentRequested?.Invoke((EquipmentTab.IsSelected || UpgradeTab.IsSelected || GroupTab.IsSelected) && IsVisible);
                LobbyRequested?.Invoke((LobbyTab.IsSelected || EquipmentTab.IsSelected) && IsVisible);
        };
        LobbyGrid.SelectionChanged += (_, _) => { if (LobbyGrid.SelectedItem != null) SelectPlayer(LobbyGrid.SelectedItem.GetType().GetProperty("Name")?.GetValue(LobbyGrid.SelectedItem) as string); };
        EquipmentPlayerSelector.SelectionChanged += (_, _) => SelectPlayer(EquipmentPlayerSelector.SelectedItem as string);
        GroupDefenseGrid.SelectionChanged += (_, _) => { if (GroupDefenseGrid.SelectedItem is ElementalDefenseRow row) SelectPlayer(row.Name); };
        Closing += (_, e) => { if (!shutdown) { e.Cancel = true; Hide(); } };
        StateChanged += (_, _) =>
        {
            if (WindowState == WindowState.Minimized) { Hide(); WindowState = WindowState.Normal; }
        };
    }
    public void UpdateGroup(OverlaySnapshot snapshot)
    {
        LobbyTab.Visibility = snapshot.Context == GameContext.Town ? Visibility.Visible : Visibility.Collapsed;
        GroupTab.Visibility = snapshot.Context == GameContext.Quest ? Visibility.Visible : Visibility.Collapsed;
        var nextLobbyKey = JsonSerializer.Serialize(snapshot.LobbyMembers.Select(m => new { m.Index, m.Name, Gear = m.Equipment?.Pieces.Select(p => p.Id).ToArray() }));
        if (lobbyKey != nextLobbyKey)
        {
            lobbyKey = nextLobbyKey;
            LobbyGrid.ItemsSource = snapshot.LobbyMembers.Select(m => new { m.Index, m.Name, EquipmentStatus = m.Equipment == null ? "Non décodé" : $"{m.Equipment.Pieces.Length} pièce(s)" }).ToArray();
            LobbyStatusText.Text = snapshot.LobbyMembers.Length > 0 ? $"{snapshot.LobbyMembers.Length} joueur(s) détecté(s)." : "Liste des joueurs indisponible.";
        }
        var rows = ElementalDefenseTable.From(snapshot);
        if (!defenseRows.SequenceEqual(rows))
        {
            defenseRows = rows;
            GroupDefenseGrid.ItemsSource = rows;
        }
        GroupDefenseGrid.Visibility = snapshot.Context == GameContext.Quest ? Visibility.Visible : Visibility.Collapsed;
    }
    private EquipmentReading? SelectedEquipment()
    {
        if (selectedPlayerName == null) return equipment;
        return lobbyMembers.FirstOrDefault(m => string.Equals(m.Name, selectedPlayerName, StringComparison.OrdinalIgnoreCase))?.Equipment
            ?? partyEquipment.FirstOrDefault(m => string.Equals(m.Name, selectedPlayerName, StringComparison.OrdinalIgnoreCase))?.Equipment;
    }
    private void SelectPlayer(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        selectedPlayerName = name;
        var lobbySelected = lobbyMembers.FirstOrDefault(m => string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase));
        var partySelected = partyEquipment.FirstOrDefault(m => string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase));
        var selectedEquipment = lobbySelected?.Equipment ?? partySelected?.Equipment;
        EquipmentCards.Children.Clear();
        EquipmentEmpty.Visibility = Visibility.Collapsed;
        if (selectedEquipment != null) EquipmentCards.Children.Add(EquipmentSheet.Create(selectedEquipment));
        else EquipmentCards.Children.Add(new TextBlock { Text = $"Ã‰quipement de {name} indisponible : les donnÃ©es individuelles ne sont pas encore dÃ©codÃ©es.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(12) });
        if (!string.Equals(EquipmentPlayerSelector.SelectedItem as string, name, StringComparison.OrdinalIgnoreCase)) EquipmentPlayerSelector.SelectedItem = name;
        EquipmentTab.IsSelected = true;
    }
    public void Shutdown() { shutdown = true; Close(); }

    public void UpdateEquipment(EquipmentReading? current, PartyEquipmentReading[]? members = null, LobbyMemberReading[]? lobby = null)
    {
        equipment = current;
        partyEquipment = members ?? Array.Empty<PartyEquipmentReading>();
        lobbyMembers = lobby ?? Array.Empty<LobbyMemberReading>();
        var selectorNames = lobbyMembers.Select(m => m.Name).Concat(partyEquipment.Select(m => m.Name)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var selectorKey = string.Join("|", selectorNames);
        if (equipmentSelectorKey != selectorKey)
        {
            equipmentSelectorKey = selectorKey;
            EquipmentPlayerSelector.ItemsSource = selectorNames;
            if (selectedPlayerName != null && selectorNames.Contains(selectedPlayerName, StringComparer.OrdinalIgnoreCase))
                EquipmentPlayerSelector.SelectedItem = selectorNames.First(n => string.Equals(n, selectedPlayerName, StringComparison.OrdinalIgnoreCase));
            else if (selectedPlayerName == null && partyEquipment.FirstOrDefault(m => m.IsLocal) is { } local)
                EquipmentPlayerSelector.SelectedItem = local.Name;
        }
        upgrades.UpdateEquipment(UpgradeTab.IsSelected && IsVisible ? SelectedEquipment() : null);
        var partyKey = JsonSerializer.Serialize(partyEquipment);
        if (partyEquipmentKey != partyKey)
        {
            partyEquipmentKey = partyKey;
            GroupEquipmentCards.Children.Clear();
            foreach (var member in partyEquipment)
            {
                var card = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
                card.Children.Add(new TextBlock { Text = member.Name + (member.IsLocal ? " (moi)" : ""), FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(4, 4, 4, 8) });
                card.Children.Add(EquipmentSheet.Create(member.Equipment));
                GroupEquipmentCards.Children.Add(card);
            }
        }
        var lobbySelected = selectedPlayerName == null ? null : lobbyMembers.FirstOrDefault(m => string.Equals(m.Name, selectedPlayerName, StringComparison.OrdinalIgnoreCase));
        var partySelected = selectedPlayerName == null ? null : partyEquipment.FirstOrDefault(m => string.Equals(m.Name, selectedPlayerName, StringComparison.OrdinalIgnoreCase));
        var selectedEquipment = lobbySelected?.Equipment ?? partySelected?.Equipment;
        var key = JsonSerializer.Serialize(new { current, selectedPlayerName, selectedEquipment });
        if (equipmentKey == key) return;
        equipmentKey = key;
        EquipmentCards.Children.Clear();
        EquipmentEmpty.Visibility = selectedEquipment != null || (selectedPlayerName == null && current is { Pieces.Length: > 0 }) ? Visibility.Collapsed : Visibility.Visible;
        if (selectedEquipment != null) EquipmentCards.Children.Add(EquipmentSheet.Create(selectedEquipment));
        else if (selectedPlayerName != null) EquipmentCards.Children.Add(new TextBlock { Text = $"Équipement de {selectedPlayerName} indisponible : les données individuelles ne sont pas encore décodées.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(12) });
        else if (current != null) EquipmentCards.Children.Add(EquipmentSheet.Create(current));
    }
}
