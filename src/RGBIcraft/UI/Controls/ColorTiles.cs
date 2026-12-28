using System.Drawing.Drawing2D;
using RGBIcraft.Core;

namespace RGBIcraft.UI.Controls;

internal sealed class ColorTiles : Control
{
    private const float TileWidth = 150f;
    private const float SingleWidth = 310f;
    private const float Gap = 10f;
    private const float TileHeight = 66f;

    private RgbColor _first = RgbColor.Black;
    private RgbColor _second = RgbColor.Black;
    private string _firstLabel = string.Empty;
    private string _secondLabel = string.Empty;
    private bool _showSecond;
    private int _selectedSlot;
    private int _hoverSlot = -1;

    public event Action<int>? SlotSelected;

    public ColorTiles()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Theme.Surface;
        TabStop = true;
        Size = new Size(310, 66);
        Loc.Bind(() => AccessibleName = Loc.T("Cores do efeito", "Effect colors"));
    }

    public void Configure(string firstLabel, string secondLabel, bool showSecond)
    {
        _firstLabel = firstLabel;
        _secondLabel = secondLabel;
        _showSecond = showSecond;
        if (!_showSecond)
        {
            _selectedSlot = 0;
        }

        Invalidate();
    }

    public void SetColors(RgbColor first, RgbColor second, int selectedSlot)
    {
        _first = first;
        _second = second;
        _selectedSlot = _showSecond ? Math.Clamp(selectedSlot, 0, 1) : 0;
        Invalidate();
    }

    private int HitTest(Point location, float scale)
    {
        var x = location.X / scale;
        var y = location.Y / scale;
        if (y < 0 || y > TileHeight)
        {
            return -1;
        }

        if (!_showSecond)
        {
            return x >= 0 && x <= SingleWidth ? 0 : -1;
        }

        if (x >= 0 && x <= TileWidth)
        {
            return 0;
        }

        if (x >= TileWidth + Gap && x <= TileWidth * 2 + Gap)
        {
            return 1;
        }

        return -1;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Prepare(g, DeviceDpi / 96f);
        g.Clear(BackColor);

        if (_showSecond)
        {
            DrawTile(g, new RectangleF(0, 0, TileWidth, TileHeight), _firstLabel, _first, 0, wide: false);
            DrawTile(g, new RectangleF(TileWidth + Gap, 0, TileWidth, TileHeight), _secondLabel, _second, 1, wide: false);
        }
        else
        {
            DrawTile(g, new RectangleF(0, 0, SingleWidth, TileHeight), _firstLabel, _first, 0, wide: true);
        }
    }

    private void DrawTile(Graphics g, RectangleF rect, string label, RgbColor color, int slot, bool wide)
    {
        var selected = _selectedSlot == slot;
        var hovered = _hoverSlot == slot;
        var inner = new RectangleF(rect.X + 0.7f, rect.Y + 0.7f, rect.Width - 1.4f, rect.Height - 1.4f);

        var fill = selected ? Color.FromArgb(0x16, 0x1D, 0x31) : Color.FromArgb(0x0D, 0x12, 0x1F);
        if (hovered && !selected)
        {
            fill = Color.FromArgb(0x13, 0x19, 0x2A);
        }

        Theme.FillRounded(g, inner, 14f, fill);
        if (selected)
        {
            Theme.DrawRounded(g, inner, 14f, Theme.AccentViolet, 1.6f);
        }
        else
        {
            Theme.DrawRounded(g, inner, 14f, hovered ? Theme.BorderStrong : Theme.Border, 1.1f);
        }

        var c = Theme.ToColor(color);
        var swatch = new RectangleF(rect.X + 13f, rect.Y + 16f, 34f, 34f);
        using (var shadow = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
        {
            Theme.FillRounded(g, new RectangleF(swatch.X, swatch.Y + 1.5f, swatch.Width, swatch.Height), 10f, shadow);
        }

        Theme.FillRounded(g, swatch, 10f, c);
        using (var gloss = new LinearGradientBrush(swatch, Color.FromArgb(56, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
        {
            using var path = Theme.RoundedRect(swatch, 10f);
            g.FillPath(gloss, path);
        }

        Theme.DrawRounded(g, swatch, 10f, Color.FromArgb(46, 255, 255, 255), 1f);

        Theme.DrawText(g, label, Theme.Small, selected ? Theme.TextSecondary : Theme.TextMuted, rect.X + 57f, rect.Y + 11f, rect.Width - 65f, 15f, ellipsis: true);
        Theme.DrawText(g, color.ToHex(), Theme.BodyStrong, Theme.TextPrimary, rect.X + 57f, rect.Y + 29f, rect.Width - 65f, 18f, ellipsis: true);

        if (selected)
        {
            using var dot = new SolidBrush(Theme.AccentViolet);
            g.FillEllipse(dot, rect.Right - 18f, rect.Y + 12f, 6f, 6f);
        }

        if (wide)
        {
            // Faixa de tons da cor atual para ocupar bem o cartão em efeitos de uma cor só.
            var tones = new RectangleF(rect.Right - 116f, rect.Y + 16f, 100f, 34f);
            using (var brush = new LinearGradientBrush(tones, Theme.Lighten(c, 0.18), Theme.Darken(c, 0.52), 0f))
            {
                Theme.FillRounded(g, tones, 10f, brush);
            }

            using (var gloss = new LinearGradientBrush(tones, Color.FromArgb(58, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
            {
                using var path = Theme.RoundedRect(tones, 10f);
                g.FillPath(gloss, path);
            }

            Theme.DrawRounded(g, tones, 10f, Color.FromArgb(54, 255, 255, 255), 1f);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var slot = HitTest(e.Location, DeviceDpi / 96f);
        if (slot != _hoverSlot)
        {
            _hoverSlot = slot;
            Cursor = slot >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverSlot != -1)
        {
            _hoverSlot = -1;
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

        Focus();
        var slot = HitTest(e.Location, DeviceDpi / 96f);
        if (slot >= 0)
        {
            _selectedSlot = slot;
            Invalidate();
            SlotSelected?.Invoke(slot);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_showSecond && e.KeyCode is Keys.Left or Keys.Right)
        {
            _selectedSlot = _selectedSlot == 0 ? 1 : 0;
            Invalidate();
            SlotSelected?.Invoke(_selectedSlot);
            e.Handled = true;
        }
    }
}
