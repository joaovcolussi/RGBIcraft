using System.Drawing.Drawing2D;
using RGBIcraft.Core;

namespace RGBIcraft.UI.Controls;

internal sealed class ModernSlider : Control
{
    private const float LogicalWidth = 300f;
    private const float LogicalHeight = 32f;
    private const float TrackInset = 10f;
    private const float TrackHeight = 6f;
    private const float KnobRadius = 9f;

    private int _value;
    private bool _dragging;
    private bool _hovered;

    public event Action<int>? ValueChanged;

    public int Value => _value;

    public ModernSlider()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Theme.Surface;
        TabStop = true;
        Size = new Size(300, 32);
        Loc.Bind(() => AccessibleName = Loc.T("Controle deslizante", "Slider"));
    }

    public void SetValueSilent(int value)
    {
        value = Math.Clamp(value, 0, 100);
        if (_value != value)
        {
            _value = value;
            Invalidate();
        }
    }

    private float TrackWidth => Math.Max(1f, LogicalWidth - TrackInset * 2f);

    private float KnobX => TrackInset + TrackWidth * (_value / 100f);

    private void SetFromMouse(int x)
    {
        var scale = DeviceDpi / 96f;
        var logicalX = x / scale;
        var value = (int)Math.Round(Math.Clamp((logicalX - TrackInset) / TrackWidth, 0f, 1f) * 100f);
        if (value != _value)
        {
            _value = value;
            Invalidate();
            ValueChanged?.Invoke(_value);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Prepare(g, DeviceDpi / 96f);
        g.Clear(BackColor);

        var centerY = LogicalHeight / 2f;
        var track = new RectangleF(TrackInset, centerY - TrackHeight / 2f, TrackWidth, TrackHeight);
        var enabled = Enabled;

        Theme.FillRounded(g, track, TrackHeight / 2f, enabled ? Color.FromArgb(0x23, 0x2B, 0x43) : Color.FromArgb(0x1A, 0x20, 0x32));

        var knobX = KnobX;
        var fillWidth = knobX - TrackInset;
        if (fillWidth > 0.5f)
        {
            var fillRect = new RectangleF(TrackInset, track.Y, Math.Max(TrackHeight, fillWidth), TrackHeight);
            if (enabled)
            {
                using var brush = new LinearGradientBrush(track, Theme.AccentViolet, Theme.AccentCyan, 0f);
                Theme.FillRounded(g, fillRect, TrackHeight / 2f, brush);
            }
            else
            {
                Theme.FillRounded(g, new RectangleF(TrackInset, track.Y, fillWidth, TrackHeight), TrackHeight / 2f, Color.FromArgb(0x3A, 0x44, 0x5F));
            }
        }

        if (enabled && (_hovered || _dragging || Focused))
        {
            using var halo = new SolidBrush(Color.FromArgb(_dragging ? 46 : 30, Theme.AccentViolet));
            g.FillEllipse(halo, knobX - KnobRadius - 5f, centerY - KnobRadius - 5f, (KnobRadius + 5f) * 2f, (KnobRadius + 5f) * 2f);
        }

        // Sombra do botão.
        using (var shadow = new SolidBrush(Color.FromArgb(85, 0, 0, 0)))
        {
            g.FillEllipse(shadow, knobX - KnobRadius, centerY - KnobRadius + 1.4f, KnobRadius * 2f, KnobRadius * 2f);
        }

        var knobColor = enabled ? Color.White : Color.FromArgb(0x6C, 0x77, 0x93);
        using (var knob = new SolidBrush(knobColor))
        {
            g.FillEllipse(knob, knobX - KnobRadius, centerY - KnobRadius, KnobRadius * 2f, KnobRadius * 2f);
        }

        if (enabled)
        {
            using var dot = new SolidBrush(Focused || _dragging ? Theme.AccentViolet : Color.FromArgb(0x5F, 0x49, 0xE8));
            g.FillEllipse(dot, knobX - 3.6f, centerY - 3.6f, 7.2f, 7.2f);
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
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || !Enabled)
        {
            return;
        }

        Focus();
        _dragging = true;
        Capture = true;
        SetFromMouse(e.X);
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragging)
        {
            SetFromMouse(e.X);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_dragging && e.Button == MouseButtons.Left)
        {
            _dragging = false;
            Capture = false;
            Invalidate();
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!Enabled)
        {
            return;
        }

        var delta = e.Delta > 0 ? 2 : -2;
        var value = Math.Clamp(_value + delta, 0, 100);
        if (value != _value)
        {
            _value = value;
            Invalidate();
            ValueChanged?.Invoke(_value);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled)
        {
            return;
        }

        var next = e.KeyCode switch
        {
            Keys.Left or Keys.Down => _value - (e.Shift ? 10 : 1),
            Keys.Right or Keys.Up => _value + (e.Shift ? 10 : 1),
            Keys.Home => 0,
            Keys.End => 100,
            Keys.PageDown => _value - 10,
            Keys.PageUp => _value + 10,
            _ => _value,
        };
        next = Math.Clamp(next, 0, 100);
        if (next != _value)
        {
            _value = next;
            Invalidate();
            ValueChanged?.Invoke(_value);
            e.Handled = true;
        }
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (!Enabled)
        {
            _hovered = false;
            _dragging = false;
        }

        Invalidate();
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
