using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace RainOverlay.App;
internal sealed class TrayMenu : IDisposable
{
    private readonly Forms.NotifyIcon icon;
    private readonly Forms.ContextMenuStrip menu;
    private readonly Drawing.Icon image;
    public TrayMenu(Action open, Action edit, Action quit)
    {
        menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Ouvrir le menu", null, (_, _) => open());
        menu.Items.Add("Déplacer les barres de PV", null, (_, _) => edit());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Quitter RainOverlay", null, (_, _) => quit());
        using var iconStream = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Assets/RainOverlay.ico", UriKind.Absolute))?.Stream ?? throw new InvalidOperationException("Icône RainOverlay introuvable.");
        image = (Drawing.Icon)new Drawing.Icon(iconStream).Clone();
        icon = new Forms.NotifyIcon { Icon = image, Text = $"RainOverlay {BuildInfo.Version}", ContextMenuStrip = menu, Visible = true };
        icon.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) open(); };
    }
    public void Dispose() { icon.Visible = false; icon.Dispose(); menu.Dispose(); image.Dispose(); }
}
