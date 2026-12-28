using System.ComponentModel;
using System.Drawing.Drawing2D;
using RGBIcraft.Core;

namespace RGBIcraft.UI.Controls;

internal sealed class EffectChip : Control
{
    private bool _selected;
    private bool _hovered;

    public EffectMode Mode { get; }
    public event Action<EffectMode>? Clicked;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected != value)
            {
                _selected = value;
                Invalidate();
            }
        }
    }

    public EffectChip(EffectMode mode)
    {
        Mode = mode;
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Theme.Background;
        TabStop = true;
        Cursor = Cursors.Hand;
        Loc.Bind(() =>
        {
            AccessibleName = Loc.T($"Efeito {EffectCatalog.Name(mode)}", $"{EffectCatalog.Name(mode)} effect");
            AccessibleDescription = EffectCatalog.Description(mode);
        });
        Size = new Size(121, 58);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Prepare(g, DeviceDpi / 96f);
        g.Clear(BackColor);

        const float w = 121f;
        const float h = 58f;
        var rect = new RectangleF(0.8f, 0.8f, w - 1.6f, h - 1.6f);
        var focused = Focused;

        if (_selected)
        {
            using var fill = new LinearGradientBrush(rect, Color.FromArgb(0x1A, 0x20, 0x37), Color.FromArgb(0x15, 0x1B, 0x30), 90f);
            Theme.FillRounded(g, rect, 14f, fill);
            using var border = new LinearGradientBrush(rect, Theme.AccentViolet, Theme.AccentCyan, 10f);
            using var pen = new Pen(border, 1.5f);
            Theme.DrawRounded(g, rect, 13f, pen);
        }
        else
        {
            Theme.FillRounded(g, rect, 14f, _hovered ? Theme.SurfaceHover : Theme.Surface);
            Theme.DrawRounded(g, rect, 14f, _hovered ? Theme.BorderStrong : Theme.Border, 1.1f);
        }

        if (focused)
        {
            Theme.DrawRounded(g, new RectangleF(3.2f, 3.2f, w - 6.4f, h - 6.4f), 11f, Theme.WithAlpha(Theme.AccentCyan, 150), 1.1f);
        }

        Icons.DrawEffectIcon(g, Mode, new RectangleF(w / 2f - 12f, 8f, 24f, 24f), _selected);

        var color = _selected || _hovered ? Theme.TextPrimary : Theme.TextSecondary;
        Theme.DrawText(
            g,
            EffectCatalog.Name(Mode),
            Theme.ChipFont,
            color,
            4f,
            35f,
            w - 8f,
            17f,
            StringAlignment.Center,
            StringAlignment.Center,
            ellipsis: true);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hovered = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            Focus();
            Clicked?.Invoke(Mode);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            Clicked?.Invoke(Mode);
            e.Handled = true;
        }
    }

    protected override void OnGotFocus(EventArgs e)
    {
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        Invalidate();
        base.OnLostFocus(e);
    }
}
