using System.Drawing.Drawing2D;
using RGBIcraft.Core;

namespace RGBIcraft.UI.Controls;

internal sealed class Sidebar : Control
{
    private const float LogicalWidth = 228f;
    private const float LogicalHeight = 760f;

    private static readonly RectangleF[] NavRects =
    [
        new(14f, 122f, 200f, 46f),
        new(14f, 176f, 200f, 46f),
    ];

    private static readonly RectangleF ExitRect = new(16f, 700f, 196f, 42f);
    private static readonly RectangleF DeviceCardRect = new(16f, 588f, 196f, 98f);

    private int _selectedNav;
    private int _hoverNav = -1;
    private bool _hoverExit;

    private string _deviceTitle = Loc.T("CONECTANDO…", "CONNECTING…");
    private string _deviceDetail = "Arc B580 iCraft";
    private string _deviceSubtitle = Loc.T("preparando o controlador", "preparing the controller");
    private Color _deviceColor = Theme.Warning;

    public event Action<int>? NavChanged;
    public event Action? ExitRequested;
    public event Action? DragRequested;

    public Sidebar()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        BackColor = Theme.SidebarBottom;
        Size = new Size(228, 760);
        Loc.Bind(() => AccessibleName = Loc.T("Navegação", "Navigation"));
    }

    public void SetPage(int index)
    {
        index = Math.Clamp(index, 0, NavRects.Length - 1);
        if (_selectedNav != index)
        {
            _selectedNav = index;
            Invalidate();
        }
    }

    public void SetDevice(string title, Color color, string subtitle, string detail = "Arc B580 iCraft")
    {
        _deviceTitle = title;
        _deviceColor = color;
        _deviceSubtitle = subtitle;
        _deviceDetail = detail;
        Invalidate();
    }

    private int HitTestNav(Point location, float scale)
    {
        var p = new PointF(location.X / scale, location.Y / scale);
        for (var i = 0; i < NavRects.Length; i++)
        {
            if (NavRects[i].Contains(p))
            {
                return i;
            }
        }

        return -1;
    }

    private bool HitTestExit(Point location, float scale)
    {
        var p = new PointF(location.X / scale, location.Y / scale);
        return ExitRect.Contains(p);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Prepare(g, DeviceDpi / 96f);

        using (var background = new LinearGradientBrush(new RectangleF(0, 0, LogicalWidth, LogicalHeight), Theme.SidebarTop, Theme.SidebarBottom, 90f))
        {
            g.FillRectangle(background, 0, 0, LogicalWidth, LogicalHeight);
        }

        // Brilho decorativo no topo.
        g.SetClip(new RectangleF(0, 0, LogicalWidth, LogicalHeight));
        Theme.DrawRadialGlow(g, new RectangleF(-150f, -190f, 430f, 330f), Color.FromArgb(42, Theme.AccentViolet), Color.FromArgb(0, Theme.AccentViolet));
        Theme.DrawRadialGlow(g, new RectangleF(70f, 520f, 300f, 280f), Color.FromArgb(18, Theme.AccentCyan), Color.FromArgb(0, Theme.AccentCyan));
        g.ResetClip();

        using (var divider = new Pen(Color.FromArgb(0x1B, 0x22, 0x36), 1f))
        {
            g.DrawLine(divider, LogicalWidth - 0.5f, 0f, LogicalWidth - 0.5f, LogicalHeight);
        }

        // Marca.
        Icons.DrawLogo(g, new RectangleF(22f, 24f, 38f, 38f), 11f);
        Theme.DrawText(g, "RGBIcraft", Theme.LogoFont, Theme.TextPrimary, 70f, 23f, 145f, 26f);
        Theme.DrawText(g, "Arc B580 · iCraft", Theme.Small, Theme.TextMuted, 70f, 47f, 145f, 16f);

        // Navegação.
        Theme.DrawText(g, Loc.T("NAVEGAÇÃO", "NAVIGATION"), Theme.Micro, Theme.TextDim, 25f, 102f, 150f, 14f);
        for (var i = 0; i < NavRects.Length; i++)
        {
            DrawNavItem(g, i);
        }

        DrawDeviceCard(g);
        DrawExitButton(g);
    }

    private void DrawNavItem(Graphics g, int index)
    {
        var rect = NavRects[index];
        var active = index == _selectedNav;
        var hovered = index == _hoverNav;

        if (active)
        {
            using var fill = new LinearGradientBrush(rect, Color.FromArgb(0x20, 0x24, 0x44), Color.FromArgb(0x14, 0x1B, 0x31), 0f);
            Theme.FillRounded(g, rect, 13f, fill);
            Theme.DrawRounded(g, rect, 13f, Color.FromArgb(0x34, 0x42, 0x72), 1.1f);
            var bar = new RectangleF(rect.X, rect.Y + 11f, 3.4f, 24f);
            using var barBrush = new LinearGradientBrush(bar, Theme.AccentViolet, Theme.AccentCyan, 90f);
            Theme.FillRounded(g, bar, 1.7f, barBrush);
        }
        else if (hovered)
        {
            Theme.FillRounded(g, rect, 13f, Color.FromArgb(0x13, 0x1A, 0x2C));
        }

        var color = active || hovered ? Theme.TextPrimary : Theme.TextSecondary;
        Icons.DrawNavIcon(g, index, new RectangleF(rect.X + 19f, rect.Y + 12f, 22f, 22f), active ? Theme.TextPrimary : hovered ? Theme.TextSecondary : Theme.TextMuted);
        Theme.DrawText(g, index == 0 ? Loc.T("Iluminação", "Lighting") : Loc.T("Ajustes", "Settings"), Theme.BodyStrong, color, rect.X + 50f, rect.Y + 12f, rect.Width - 60f, 22f);
    }

    private void DrawDeviceCard(Graphics g)
    {
        Theme.FillRounded(g, DeviceCardRect, 15f, Theme.Surface);
        Theme.DrawRounded(g, DeviceCardRect, 15f, Theme.Border, 1.1f);

        // Faixa de status no topo do cartão.
        var dotCenter = new PointF(31f, 610f);
        using (var halo = new SolidBrush(Theme.WithAlpha(_deviceColor, 42)))
        {
            g.FillEllipse(halo, dotCenter.X - 7f, dotCenter.Y - 7f, 14f, 14f);
        }

        using (var dot = new SolidBrush(_deviceColor))
        {
            g.FillEllipse(dot, dotCenter.X - 3.6f, dotCenter.Y - 3.6f, 7.2f, 7.2f);
        }

        var titleColor = _deviceColor == Theme.Warning || _deviceColor == Theme.Danger ? _deviceColor : Theme.TextSecondary;
        Theme.DrawText(g, _deviceTitle, Theme.Micro, titleColor, 42f, 602f, 158f, 15f);
        Theme.DrawText(g, _deviceDetail, Theme.BodyStrong, Theme.TextPrimary, 28f, 621f, 172f, 20f, ellipsis: true);
        Theme.DrawText(g, _deviceSubtitle, Theme.Small, Theme.TextMuted, 28f, 643f, 172f, 17f, ellipsis: true);
    }

    private void DrawExitButton(Graphics g)
    {
        if (_hoverExit)
        {
            Theme.FillRounded(g, ExitRect, 12f, Color.FromArgb(0x2B, 0x16, 0x22));
            Theme.DrawRounded(g, ExitRect, 12f, Color.FromArgb(0x6C, 0x30, 0x44), 1.1f);
        }
        else
        {
            Theme.DrawRounded(g, ExitRect, 12f, Theme.Border, 1.1f);
        }

        var color = _hoverExit ? Color.FromArgb(0xFF, 0x92, 0xA8) : Theme.TextSecondary;
        var label = Loc.T("Encerrar", "Exit");
        var textSize = Theme.MeasureText(g, label, Theme.ButtonFont);
        const float iconSize = 18f;
        const float gap = 8f;
        var contentWidth = iconSize + gap + textSize.Width;
        var startX = ExitRect.X + (ExitRect.Width - contentWidth) / 2f;
        Icons.DrawPowerIcon(g, new RectangleF(startX, ExitRect.Y + 11f, iconSize, iconSize), color);
        Theme.DrawText(g, label, Theme.ButtonFont, color, startX + iconSize + gap, ExitRect.Y, textSize.Width + 2f, ExitRect.Height, StringAlignment.Near, StringAlignment.Center);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var scale = DeviceDpi / 96f;
        var nav = HitTestNav(e.Location, scale);
        var exit = nav < 0 && HitTestExit(e.Location, scale);
        if (nav != _hoverNav || exit != _hoverExit)
        {
            _hoverNav = nav;
            _hoverExit = exit;
            Cursor = nav >= 0 || exit ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverNav != -1 || _hoverExit)
        {
            _hoverNav = -1;
            _hoverExit = false;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        var scale = DeviceDpi / 96f;
        var nav = HitTestNav(e.Location, scale);
        if (nav >= 0)
        {
            if (_selectedNav != nav)
            {
                _selectedNav = nav;
                Invalidate();
                NavChanged?.Invoke(nav);
            }

            return;
        }

        if (HitTestExit(e.Location, scale))
        {
            ExitRequested?.Invoke();
            return;
        }

        DragRequested?.Invoke();
    }
}
