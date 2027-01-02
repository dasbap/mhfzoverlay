using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using RainOverlay.Core;

namespace RainOverlay.App;

internal sealed class UpgradePlannerView : StackPanel
{
    private readonly UpgradePlannerStore store = new();
    private readonly UpgradePreferences preferences;
    private readonly StackPanel rows = new();
    private readonly StackPanel totals = new();
    private readonly Dictionary<string, Func<UpgradePlanResult?>> plans = new();
    private string? identity;
    private readonly TextBlock saveStatus = Text("");
    internal UpgradePlannerView()
    {
        preferences = store.Load();
        Children.Add(Text("AMÉLIORATIONS · RÉFÉRENCE FERIAS", 17, true));
        Children.Add(Text("Choisis une ou plusieurs pièces, leur niveau de départ et la destination. Les niveaux sélectionnés servent uniquement à la comparaison.", 12));
        Children.Add(Text("Recettes et statistiques Ferias : elles peuvent différer de Rain. Les valeurs portées restent dans Équipement. Les changements de niveau ne modifient jamais le jeu.", 12));
        Children.Add(Text("Le taux critique total et le multiplicateur critique du build Rain ne sont pas encore validés. L’affinité d’arme Ferias, lorsqu’elle est connue, est présentée séparément.", 12));
        Children.Add(saveStatus); Children.Add(totals); Children.Add(rows);
    }

    internal void UpdateEquipment(EquipmentReading? reading)
    {
        string next = reading == null ? "unavailable" : reading.WeaponType + ":" + string.Join("|", reading.Pieces.Select(p => $"{p.Slot}:{p.Id}:{p.Name}:{p.Level}"));
        if (identity == next) return;
        identity = next; rows.Children.Clear(); totals.Children.Clear(); plans.Clear();
        if (reading == null) { rows.Children.Add(Text("Équipement indisponible. La connexion se contrôle dans Général.")); return; }
        try
        {
            var catalog = FeriasReferenceCatalog.Shared.Value;
            foreach (var piece in reading.Pieces)
            {
                var reference = catalog.Match(piece, reading.WeaponType);
                if (reference == null)
                {
                    rows.Children.Add(UnmatchedRow(piece));
                    continue;
                }
                rows.Children.Add(Row(catalog, piece, reference));
            }
            if (rows.Children.Count == 0) rows.Children.Add(Text("Aucune correspondance exacte dans la référence Ferias."));
            RefreshTotals();
        }
        catch (Exception ex) when (ex is IOException or JsonException or ArgumentException)
        {
            plans.Clear(); rows.Children.Clear(); totals.Children.Clear(); rows.Children.Add(Text("Référence Ferias indisponible : " + ex.Message));
        }
    }

    private static Border UnmatchedRow(EquipmentPiece piece)
    {
        var body = new StackPanel();
        body.Children.Add(Text(piece.Slot + " · " + piece.Name, 14, true));
        body.Children.Add(Text($"ID lu : 0x{piece.Id:X4}", 11));
        body.Children.Add(Text("Équipement détecté, mais aucune correspondance exacte n’est disponible dans la référence Ferias. Il reste visible ; comparaison et recette indisponibles.", 12));
        return new Border { Background = UiTheme.Brush("PanelBrush"), BorderBrush = UiTheme.Brush("ControlBrush"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(18), Margin = new Thickness(0, 0, 0, 12), Child = body };
    }
    private Border Row(FeriasReferenceCatalog catalog, EquipmentPiece piece, ReferenceEquipment reference)
    {
        string id = piece.Slot + ":" + piece.Id;
        var saved = preferences.Selections.GetValueOrDefault(id);
        var family = catalog.Family(reference.Key);
        var options = family.OrderBy(i => i.Rarity ?? int.MaxValue).ThenBy(i => i.Name)
            .SelectMany(i => i.Levels.Select(l => new Option(i, l))).ToArray();
        var body = new StackPanel();
        var title = new DockPanel();
        var icon = EquipmentGlyph.Create(piece, piece.Slot == "Arme" ? Convert.ToInt32(reference.Key[..1], 16) : null, reference.Rarity);
        icon.ToolTip = $"Icône de référence Ferias · rareté {reference.Rarity}";
        icon.Margin = new Thickness(0, 0, 12, 0); title.Children.Add(icon);
        var caption = new StackPanel(); caption.Children.Add(Text(piece.Slot + " · " + piece.Name, 14, true));
        caption.Children.Add(Text(piece.Level.HasValue ? $"Niveau porté lu : G {piece.Level}" : "Niveau porté non lu · départ de référence à sélectionner", 11));
        title.Children.Add(caption); body.Children.Add(title);
        var included = new CheckBox { Content = "Inclure dans le total des matériaux", IsChecked = saved?.Included ?? false, Margin = new Thickness(0, 8, 0, 4) };
        body.Children.Add(included);
        var start = new ComboBox { Margin = new Thickness(0, 4, 0, 8), ItemsSource = reference.Levels.Select(l => l.Number).ToArray() };
        int? starting = saved?.FromLevel ?? piece.Level;
        if (starting.HasValue && reference.Levels.Any(l => l.Number == starting)) start.SelectedItem = starting.Value;
        else if (reference.Levels.Length == 1) start.SelectedItem = reference.Levels[0].Number;
        body.Children.Add(Text("Départ dans la référence Ferias", 11)); body.Children.Add(start);
        var destination = new ComboBox { Margin = new Thickness(0, 4, 0, 8), ItemsSource = options };
        destination.SelectedItem = options.FirstOrDefault(o => o.Item.Key == saved?.TargetKey && o.Level.Number == saved.TargetLevel)
            ?? options.FirstOrDefault(o => o.Item.Key == reference.Key && o.Level.Number == (start.SelectedItem as int?));
        body.Children.Add(Text("Destination · niveau inférieur ou supérieur, ou autre rang de la même famille", 11)); body.Children.Add(destination);
        var buttons = new WrapPanel();
        var lower = new Button { Content = "− Niveau" }; var higher = new Button { Content = "+ Niveau" }; var next = new Button { Content = "Étape suivante" };
        buttons.Children.Add(lower); buttons.Children.Add(higher); buttons.Children.Add(next); body.Children.Add(buttons);
        var detail = new StackPanel(); body.Children.Add(detail);
        UpgradePlanResult? Plan() => included.IsChecked == true
            ? start.SelectedItem is int from && destination.SelectedItem is Option to
                ? UpgradePlan.Resolve(family, new(reference.Key, from), new(to.Item.Key, to.Level.Number))
                : new(UpgradePlanStatus.Unavailable, Array.Empty<ReferenceLevel>(), null)
            : null;
        plans[id] = Plan;
        bool initializing = true;
        void Refresh(bool changed)
        {
            detail.Children.Clear();
            if (start.SelectedItem is int from && destination.SelectedItem is Option to)
            {
                var baseline = reference.Levels.Single(l => l.Number == from);
                var preview = new DockPanel { Margin = new Thickness(0, 10, 0, 8) };
                var previewPiece = piece with { Id = Convert.ToInt32(to.Item.Key[1..], 16), Name = to.Item.Name, Level = null };
                preview.Children.Add(EquipmentGlyph.Create(previewPiece,
                    piece.Slot == "Arme" ? Convert.ToInt32(reference.Key[..1], 16) : null, to.Item.Rarity));
                preview.Children.Add(Text($"Destination Ferias : {to.Item.Name} · niveau {to.Level.Number}", 13, true));
                detail.Children.Add(preview);
                Compare(detail, "Défense Ferias", baseline.Defense, to.Level.Defense);
                int? type = piece.Slot == "Arme" ? Convert.ToInt32(reference.Key[..1], 16) : null;
                Compare(detail, "Attaque arme Ferias", WeaponAttackDisplay.FromTrueAttack(baseline.TrueAttack, type), WeaponAttackDisplay.FromTrueAttack(to.Level.TrueAttack, type));
                Compare(detail, "Affinité arme Ferias", baseline.Affinity, to.Level.Affinity, "%");
                if (to.Item.Rarity.HasValue) detail.Children.Add(Text($"Rareté de référence : {to.Item.Rarity}", 11));
                var result = UpgradePlan.Resolve(family, new(reference.Key, from), new(to.Item.Key, to.Level.Number));
                detail.Children.Add(Text(result.Status switch
                {
                    UpgradePlanStatus.Unchanged => "Même équipement et même niveau de référence.",
                    UpgradePlanStatus.ComparisonOnly => "Comparaison uniquement : aucun trajet d’amélioration ni remboursement supposé.",
                    UpgradePlanStatus.Ambiguous => "Plusieurs trajets possibles : coût indisponible.",
                    UpgradePlanStatus.Upgrade when result.Materials != null => $"Trajet Ferias · {result.Steps.Length} étape(s)",
                    _ => "Recette complète indisponible pour ce trajet."
                }, 12));
                if (result.Materials != null) foreach (var material in result.Materials) detail.Children.Add(Text(Material(material.ItemId, material.Quantity), 12));
                var copy = new Button { Content = "Copier le lien de la fiche Ferias", HorizontalAlignment = HorizontalAlignment.Left };
                copy.Click += (_, _) =>
                {
                    try { Clipboard.SetText(FeriasReferenceCatalog.SourceUrl + to.Item.SourcePath); }
                    catch (System.Runtime.InteropServices.COMException) { saveStatus.Text = "Presse-papiers indisponible."; }
                };
                detail.Children.Add(copy);
            }
            else detail.Children.Add(Text("Sélectionne un niveau de départ et une destination."));
            if (changed && !initializing)
            {
                preferences.Selections[id] = new(start.SelectedItem as int?, (destination.SelectedItem as Option)?.Item.Key,
                    (destination.SelectedItem as Option)?.Level.Number, included.IsChecked == true)
                    { Extra = saved?.Extra };
                try { store.Save(preferences); saveStatus.Text = "Comparaisons enregistrées."; }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { saveStatus.Text = "Enregistrement indisponible : " + ex.Message; }
                RefreshTotals();
            }
        }
        start.SelectionChanged += (_, _) => Refresh(true);
        destination.SelectionChanged += (_, _) => { if (!initializing) included.IsChecked = true; Refresh(true); };
        included.Checked += (_, _) => Refresh(true); included.Unchecked += (_, _) => Refresh(true);
        lower.Click += (_, _) => Move(-1);
        higher.Click += (_, _) => Move(1);
        void Move(int delta)
        {
            if (destination.SelectedItem is Option current)
            {
                var candidate = options.FirstOrDefault(o => o.Item.Key == current.Item.Key && o.Level.Number == current.Level.Number + delta);
                if (candidate != null) destination.SelectedItem = candidate;
            }
        }
        next.Click += (_, _) =>
        {
            if (destination.SelectedItem is not Option current) return;
            var candidates = options.Where(o => o.Item.Key == current.Item.Key && o.Level.Number == current.Level.Number + 1).ToArray();
            if (candidates.Length == 0) candidates = options.Where(o => o.Level.Number == 1
                && o.Item.Parents.Any(p => p.Key == current.Item.Key && current.Level.Number >= p.Level)).ToArray();
            if (candidates.Length == 1) destination.SelectedItem = candidates[0];
            else saveStatus.Text = candidates.Length > 1 ? "Plusieurs branches : choisis la destination dans la liste." : "Aucune étape suivante connue dans Ferias.";
        };
        Refresh(false); initializing = false;
        return new Border { Style = (Style)FindResource("Section"), Child = body };
    }

    private void RefreshTotals()
    {
        totals.Children.Clear();
        var selected = plans.Values.Select(p => p()).Where(p => p != null).Cast<UpgradePlanResult>().ToArray();
        if (selected.Length == 0) { totals.Children.Add(Text("Coche les pièces à regrouper dans la liste des matériaux.", 12)); return; }
        var total = UpgradePlan.Total(selected);
        totals.Children.Add(Text($"MATÉRIAUX FERIAS · {selected.Length} PIÈCE(S) SÉLECTIONNÉE(S)", 13, true));
        if (total == null)
        {
            totals.Children.Add(Text(selected.All(p => p.Status == UpgradePlanStatus.Unchanged) ? "Aucune amélioration sélectionnée."
                : "Total indisponible : une sélection est une comparaison ou possède un trajet/une recette indisponible.", 12)); return;
        }
        foreach (var material in total) totals.Children.Add(Text(Material(material.ItemId, material.Quantity), 13));
    }
    private static string Material(int id, long count) => $"{count:N0} × {GearCatalog.Find("Item", id) ?? $"Objet 0x{id:X4} (nom indisponible)"}";
    private static void Compare(Panel panel, string label, int? from, int? to, string suffix = "")
    {
        if (from.HasValue && to.HasValue) panel.Children.Add(Text($"{label} : {from}{suffix} → {to}{suffix} ({to - from:+0;-0;0}{suffix})", 12));
    }
    private static TextBlock Text(string value, int size = 13, bool bold = false) => new() { Text = value,
        FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap,
        Foreground = UiTheme.Brush("TextBrush"), Margin = new Thickness(0, 0, 0, 9) };
    private sealed record Option(ReferenceEquipment Item, ReferenceLevel Level)
    {
        public override string ToString() => $"{Item.Name} · niveau {Level.Number}";
    }
}
