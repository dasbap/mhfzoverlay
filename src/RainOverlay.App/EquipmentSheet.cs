using System.Windows;
using System.Windows.Controls;
using RainOverlay.Core;

namespace RainOverlay.App;

/// <summary>Menu-only character sheet. No memory access and no calculated game statistics.</summary>
internal static class EquipmentSheet
{
    public static FrameworkElement Create(EquipmentReading reading)
    {
        var layout = new Grid();
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var equipment = new StackPanel();
        var character = new StackPanel();
        layout.Children.Add(equipment); Grid.SetColumn(character, 2); layout.Children.Add(character);
        foreach (var piece in reading.Pieces) equipment.Children.Add(Piece(piece, reading.WeaponType));
        AddStatistics(character, reading.Statistics);
        AddSkills(character, "Talents actifs", reading.ActiveSkills, "AccentBrush");
        AddSkills(character, "Talents automatiques", reading.AutomaticSkills, "Player3Brush");
        AddSkills(character, "Talents Z", reading.ZenithSkills, "Player2Brush");
        return layout;
    }

    public static FrameworkElement Create(PartyEquipmentReading[] members)
    {
        var root = new StackPanel();
        foreach (var member in members.OrderByDescending(member => member.IsLocal).ThenBy(member => member.NativeActor))
        {
            string role = member.IsLocal ? "Joueur local" : "Membre du groupe";
            root.Children.Add(Text($"{member.Name}  ·  {role}", 16, "AccentBrush", true, 12));
            if (member.Equipment.Pieces.Length == 0)
                root.Children.Add(Text("Équipement non disponible pour ce membre.", 12, "SecondaryTextBrush", false, 6));
            else
                root.Children.Add(Create(member.Equipment));
        }
        return root;
    }
    private static Border Piece(EquipmentPiece piece, int? type)
    {
        var body = new StackPanel();
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
        header.ColumnDefinitions.Add(new ColumnDefinition());
        header.Children.Add(EquipmentGlyph.Create(piece, type));
        var title = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        title.Children.Add(Text(piece.Slot.ToUpperInvariant(), 10, "SecondaryTextBrush"));
        title.Children.Add(Text(piece.Name, 14, "TextBrush", true));
        Grid.SetColumn(title, 1); header.Children.Add(title); body.Children.Add(header);
        if (piece.Level is int level) body.Children.Add(Text($"Niveau G {level}", 12, "AccentBrush"));
        foreach (var decoration in piece.Decorations)
        {
            var row = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
            row.ColumnDefinitions.Add(new ColumnDefinition());
            var socket = Text($"◆{decoration.Slot}", 10, "Player2Brush");
            socket.ToolTip = $"Décoration · emplacement {decoration.Slot}";
            row.Children.Add(socket);
            var name = Text(decoration.Name, 12, "SecondaryTextBrush");
            Grid.SetColumn(name, 1); row.Children.Add(name); body.Children.Add(row);
        }
        foreach (var sigil in piece.Sigils)
        {
            var effects = new StackPanel();
            effects.Children.Add(Text($"◈ Sigil {sigil.Index}", 11, "AccentBrush", true));
            foreach (var effect in sigil.Effects)
                effects.Children.Add(Text($"{effect.Name}  {effect.Value:+0;-0;0}", 12, "TextBrush"));
            body.Children.Add(new Border { Child = effects, Background = UiTheme.Brush("ControlBrush"),
                Padding = new Thickness(10, 7, 10, 7), CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 10, 0, 0) });
        }
        return Card(body);
    }

    private static void AddStatistics(Panel target, PlayerStatistics? stats)
    {
        if (stats == null) return;
        var body = new StackPanel();
        body.Children.Add(Text("CARACTÉRISTIQUES", 11, "SecondaryTextBrush", true));
        AddNumber(body, "Défense totale", stats.Defense, true);
        AddNumber(body, "Attaque personnage", stats.DisplayedAttack, true);
        AddNumber(body, "Attaque de l’arme", stats.Attack);
        AddNumber(body, "Attaque brute", stats.TrueAttack);
        AddNumber(body, "PV actuels", stats.Health);
        AddNumber(body, "Endurance", stats.Stamina);
        if (stats.Resistances is { Length: 5 } values)
        {
            body.Children.Add(Text("RÉSISTANCES", 10, "SecondaryTextBrush", true, 16));
            var names = new[] { "Feu", "Eau", "Foudre", "Glace", "Dragon" };
            for (int i = 0; i < 5; i++) AddNumber(body, names[i], values[i].ToString("0.##"));
        }
        if (body.Children.Count > 1) target.Children.Add(Card(body));
    }

    private static void AddNumber(Panel body, string label, int? value, bool prominent = false)
    {
        if (value.HasValue) AddNumber(body, label, value.Value.ToString("N0"), prominent);
    }
    private static void AddNumber(Panel body, string label, string value, bool prominent = false)
    {
        var row = new Grid { Margin = new Thickness(0, prominent ? 10 : 7, 0, 0) };
        row.ColumnDefinitions.Add(new ColumnDefinition());
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.Children.Add(Text(label, 12, "SecondaryTextBrush"));
        var number = Text(value, prominent ? 22 : 13, "TextBrush", true);
        number.Margin = new Thickness(10, 0, 0, 0);
        Grid.SetColumn(number, 1); row.Children.Add(number); body.Children.Add(row);
    }

    private static void AddSkills(Panel target, string title, EquipmentSkill[]? skills, string color)
    {
        if (skills == null && title == "Talents automatiques") return;
        var body = new StackPanel();
        body.Children.Add(Text(title.ToUpperInvariant(), 11, color, true));
        if (skills == null)
            body.Children.Add(Text("Donnees de talents non decodees pour cet equipement.", 12, "SecondaryTextBrush", false, 8));
        else if (skills.Length == 0)
            body.Children.Add(Text(title == "Talents Z" ? "Aucun talent Z detecte." : "Aucun talent actif calcule.", 12, "SecondaryTextBrush", false, 8));
        else
        {
            foreach (var skill in skills)
            {
                var line = Text($"- {skill.Name}", 13, "TextBrush", true, 9);
                var tooltip = new List<string>();
                if (!string.IsNullOrWhiteSpace(skill.Description)) tooltip.Add(skill.Description);
                if (!string.IsNullOrWhiteSpace(skill.Source)) tooltip.Add($"Source : {skill.Source}");
                if (tooltip.Count > 0) line.ToolTip = string.Join(Environment.NewLine + Environment.NewLine, tooltip);
                body.Children.Add(line);
            }
        }
        target.Children.Add(Card(body));
    }    private static TextBlock Text(string value, int size, string color, bool bold = false, int top = 0)
        => new() { Text = value, FontSize = size, Foreground = UiTheme.Brush(color),
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, top, 0, 0), VerticalAlignment = VerticalAlignment.Center };
    private static Border Card(UIElement child) => new() { Child = child, Background = UiTheme.Brush("PanelBrush"),
        BorderBrush = UiTheme.Brush("ControlBrush"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6),
        Padding = new Thickness(14), Margin = new Thickness(0, 0, 0, 12) };
}
