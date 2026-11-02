using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RainOverlay.Core;

namespace RainOverlay.App;

internal static class EquipmentGlyph
{
    // Slot silhouettes are native vectors. The weapon masks come from the old project's icons.
    public static FrameworkElement Create(EquipmentPiece piece, int? weaponType, int? referenceRarity = null)
    {
        bool weapon = piece.Slot == "Arme";
        // Rarity/level colors have no validated source yet. Never substitute a category color.
        var referenceHex = FeriasAppearance.RarityColor(referenceRarity);
        var color = referenceHex == null ? UiTheme.Brush("TextBrush")
            : new SolidColorBrush((Color)ColorConverter.ConvertFromString(referenceHex));
        var grid = new Grid { Width = 48, Height = 48, ToolTip = piece.Slot };
        var icon = weapon ? EquipmentAppearance.WeaponIcon(weaponType) : null;
        if (FeriasAppearance.ArmorIcon(piece.Slot) is int tile)
        {
            var bitmap = new System.Windows.Media.Imaging.BitmapImage(new Uri($"pack://application:,,,/Assets/Ferias/tile{tile:D3}.png"));
            System.Windows.Media.Imaging.BitmapSource source = bitmap;
            if (referenceHex != null)
            {
                var converted = new System.Windows.Media.Imaging.FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
                int stride = converted.PixelWidth * 4;
                var pixels = new byte[stride * converted.PixelHeight]; converted.CopyPixels(pixels, stride, 0);
                var tint = ((SolidColorBrush)color).Color;
                for (int p = 0; p < pixels.Length; p += 4)
                {
                    int light = (pixels[p] + pixels[p + 1] + pixels[p + 2]) / 3;
                    if (light <= 32) continue; // preserve the black outline and details
                    pixels[p] = (byte)(tint.B * light / 255); pixels[p + 1] = (byte)(tint.G * light / 255); pixels[p + 2] = (byte)(tint.R * light / 255);
                }
                source = System.Windows.Media.Imaging.BitmapSource.Create(converted.PixelWidth, converted.PixelHeight,
                    96, 96, PixelFormats.Bgra32, null, pixels, stride);
            }
            source.Freeze();
            grid.Children.Add(new Image { Source = source, Margin = new Thickness(5), Stretch = Stretch.Uniform });
        }
        else if (icon != null)
        {
            var mask = new ImageBrush(new System.Windows.Media.Imaging.BitmapImage(
                new Uri($"pack://application:,,,/Assets/Equipment/{icon}.png"))) { Stretch = Stretch.Uniform };
            grid.Children.Add(new Border { Background = color, OpacityMask = mask, Margin = new Thickness(5) });
        }
        else
        {
            string shape = piece.Slot switch
            {
                "Tête" => "M5,15 L5,10 10,4 22,4 27,10 27,15 24,15 24,26 18,28 18,20 14,20 14,28 8,26 8,15 Z M10,12 L22,12 22,16 10,16 Z",
                "Torse" => "M11,4 L21,4 23,8 29,9 27,17 23,15 24,28 8,28 9,15 5,17 3,9 9,8 Z M12,9 L16,13 20,9",
                "Bras" => "M6,5 L13,5 15,12 13,18 13,27 4,27 4,19 6,12 Z M19,5 L26,5 26,12 28,19 28,27 19,27 19,18 17,12 Z",
                "Taille" => "M8,5 L24,5 24,10 29,27 19,25 16,18 13,25 3,27 8,10 Z M8,10 L24,10",
                "Jambes" => "M7,4 L25,4 24,16 26,27 18,27 16,13 14,27 6,27 8,16 Z",
                _ => "M8,5 L24,5 27,11 24,27 8,27 5,11 Z M8,12 L24,12 M10,19 L22,19"
            };
            var path = new System.Windows.Shapes.Path { Data = Geometry.Parse(shape), Fill = color,
                Stroke = UiTheme.Brush("BaseBrush"), StrokeThickness = 1.2, Stretch = Stretch.Uniform,
                Margin = new Thickness(5) };
            grid.Children.Add(path);
        }
        var zenith = EquipmentAppearance.ZenithLabel(piece);
        if (zenith != null)
            grid.Children.Add(new Border { Background = UiTheme.Brush("BaseBrush"), CornerRadius = new CornerRadius(3),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom,
                Padding = new Thickness(3, 0, 3, 1), Child = new TextBlock { Text = zenith, FontSize = 10,
                    FontWeight = FontWeights.Bold, Foreground = color } });
        return grid;
    }
}
