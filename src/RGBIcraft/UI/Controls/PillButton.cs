using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace RGBIcraft.UI.Controls;

internal enum PillButtonStyle
{
    Primary,
    Secondary,
    Ghost,
}

internal enum PillIcon
{
    None,
    Check,
    Power,
    Folder,
    Refresh,
}

internal sealed class PillButton : Control
{
    private bool _hovered;
    private bool _pressed;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public PillButtonStyle Style { get; set; } = PillButtonStyle.Secondary;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public PillIcon Icon { get; set; } = PillIcon.None;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Label { get; set; } = string.Empty;
    public event Action? Clicked;

    public PillButton()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Theme.Surface;
        TabStop = true;
        Cursor = Cursors.Hand;
        Size = new Size(120, 38);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var scale = DeviceDpi / 96f;
        Theme.Prepare(g, scale);
        g.Clear(BackColor);

        var w = Width / scale;
        var h = Height / scale;
        var rect = new RectangleF(0.8f, 0.8f, w - 1.6f, h - 1.6f);
        var radius = h >= 40f ? 12f : 10f;
        var enabled = Enabled;

        switch (Style)
        {
            case PillButtonStyle.Primary:
            {
                if (enabled)
                {
                    using var brush = new LinearGradientBrush(rect, Theme.AccentViolet, Theme.AccentCyan, 0f);
                    Theme.FillRounded(g, rect, radius, brush);
                    if (_hovered)
                    {
                        Theme.FillRounded(g, rect, radius, Color.FromArgb(_pressed ? 0 : 28, 255, 255, 255));
                    }

                    if (_pressed)
                    {
                        Theme.FillRounded(g, rect, radius, Color.FromArgb(34, 0, 0, 0));
                    }
                }
                else
                {
                    Theme.FillRounded(g, rect, radius, Color.FromArgb(0x21, 0x28, 0x3B));
                }

                break;
            }

            case PillButtonStyle.Secondary:
            {
                var fill = enabled
                    ? _pressed ? Color.FromArgb(0x11, 0x17, 0x28) : _hovered ? Color.FromArgb(0x1E, 0x27, 0x40) : Theme.SurfaceRaised
                    : Color.FromArgb(0x12, 0x17, 0x25);
                Theme.FillRounded(g, rect, radius, fill);
                Theme.DrawRounded(g, rect, radius, enabled && _hovered ? Color.FromArgb(0x46, 0x56, 0x7F) : Theme.Border, 1.1f);
                break;
            }

            default:
            {
                if (_hovered && enabled)
                {
                    Theme.FillRounded(g, rect, radius, _pressed ? Color.FromArgb(0x11, 0x17, 0x28) : Theme.SurfaceHover);
                }

                Theme.DrawRounded(g, rect, radius, _hovered && enabled ? Theme.BorderStrong : Theme.Border, 1.1f);
                break;
            }
        }

        if (Focused && enabled)
        {
            Theme.DrawRounded(g, new RectangleF(2.6f, 2.6f, w - 5.2f, h - 5.2f), radius - 2f, Theme.WithAlpha(Theme.AccentCyan, 160), 1.1f);
        }

        var textColor = Style == PillButtonStyle.Primary
            ? enabled ? Color.White : Theme.TextDim
            : enabled ? _hovered ? Theme.TextPrimary : Theme.TextSecondary : Theme.TextDim;

        var textSize = Theme.MeasureText(g, Label, Theme.ButtonFont);
        var iconWidth = Icon == PillIcon.None ? 0f : 17f;
        var iconGap = Icon == PillIcon.None ? 0f : 7f;
        var contentWidth = iconWidth + iconGap + textSize.Width;
        var startX = (w - contentWidth) / 2f;

        if (Icon != PillIcon.None)
        {
            DrawIcon(g, new RectangleF(startX, (h - 17f) / 2f, 17f, 17f), textColor);
        }

        Theme.DrawText(
            g,
            Label,
            Theme.ButtonFont,
            textColor,
            startX + iconWidth + iconGap,
            0f,
            textSize.Width + 2f,
            h,
            StringAlignment.Near,
            StringAlignment.Center);
    }

    private void DrawIcon(Graphics g, RectangleF rect, Color color)
    {
        switch (Icon)
        {
            case PillIcon.Check:
                Icons.DrawCheck(g, rect, color, 2.2f);
                break;
            case PillIcon.Power:
                Icons.DrawPowerIcon(g, rect, color);
                break;
            case PillIcon.Folder:
            {
                using var pen = new Pen(color, 1.6f) { LineJoin = LineJoin.Round };
                var scale = rect.Width / 24f;
                var ox = rect.X;
                var oy = rect.Y;
                PointF P(float x, float y) => new(ox + x * scale, oy + y * scale);
                using var path = new GraphicsPath();
                path.AddLines(new[]
                {
                    P(3.5f, 7f), P(9.5f, 7f), P(11.5f, 9.5f), P(20.5f, 9.5f), P(20.5f, 18f), P(3.5f, 18f), P(3.5f, 7f),
                });
                g.DrawPath(pen, path);
                g.DrawLine(pen, P(3.5f, 11.5f), P(20.5f, 11.5f));
                break;
            }

            case PillIcon.Refresh:
            {
                using var pen = new Pen(color, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                var scale = rect.Width / 24f;
                var box = new RectangleF(rect.X + 4f * scale, rect.Y + 4f * scale, 16f * scale, 16f * scale);
                g.DrawArc(pen, box, -40, 300);
                using var arrow = new SolidBrush(color);
                var tip = new PointF[]
                {
                    new(rect.X + 19.5f * scale, rect.Y + 4.2f * scale),
                    new(rect.X + 20.2f * scale, rect.Y + 10.2f * scale),
                    new(rect.X + 14.7f * scale, rect.Y + 8.2f * scale),
                };
                g.FillPolygon(arrow, tip);
                break;
            }
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        _pressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && Enabled)
        {
            Focus();
            _pressed = true;
            Capture = true;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || !_pressed)
        {
            return;
        }

        _pressed = false;
        Capture = false;
        Invalidate();
        if (Enabled && ClientRectangle.Contains(e.Location))
        {
            Clicked?.Invoke();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (Enabled && e.KeyCode is Keys.Space or Keys.Enter)
        {
            Clicked?.Invoke();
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

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        _hovered = false;
        _pressed = false;
        Invalidate();
    }
}
