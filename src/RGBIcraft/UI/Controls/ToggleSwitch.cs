using System.Drawing.Drawing2D;
using RGBIcraft.Core;

namespace RGBIcraft.UI.Controls;

internal sealed class ToggleSwitch : Control
{
    private const float LogicalWidth = 50f;
    private const float LogicalHeight = 28f;

    private readonly System.Windows.Forms.Timer _timer;
    private bool _checked;
    private float _position;
    private bool _hovered;

    public event Action<bool>? CheckedChanged;

    public bool Checked => _checked;

    public ToggleSwitch()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Theme.Surface;
        TabStop = true;
        Cursor = Cursors.Hand;
        Size = new Size(50, 28);
        Loc.Bind(() => AccessibleName = Loc.T("Interruptor", "Switch"));
        AccessibleRole = AccessibleRole.CheckButton;
        _timer = new System.Windows.Forms.Timer { Interval = 15 };
        _timer.Tick += OnTick;
    }

    public void SetChecked(bool value, bool raiseEvent = false)
    {
        if (_checked == value)
        {
            return;
        }

        _checked = value;
        startAnimation();
        Invalidate();
        if (raiseEvent)
        {
            CheckedChanged?.Invoke(_checked);
        }
    }

    private void startAnimation()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            _position = _checked ? 1f : 0f;
            return;
        }

        _timer.Start();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var target = _checked ? 1f : 0f;
        var delta = 0.18f;
        if (Math.Abs(_position - target) <= delta)
        {
            _position = target;
            _timer.Stop();
        }
        else
        {
            _position += _position < target ? delta : -delta;
        }

        Invalidate();
    }

    private void Toggle()
    {
        SetChecked(!_checked, raiseEvent: true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Prepare(g, DeviceDpi / 96f);
        g.Clear(BackColor);

        var track = new RectangleF(0.6f, 0.6f, LogicalWidth - 1.2f, LogicalHeight - 1.2f);
        Theme.FillRounded(g, track, 13.4f, Color.FromArgb(0x22, 0x2A, 0x41));

        if (_position > 0.001f)
        {
            var alpha = (int)Math.Round(255 * _position);
            using var brush = new LinearGradientBrush(track, Theme.WithAlpha(Theme.AccentViolet, alpha), Theme.WithAlpha(Theme.AccentCyan, alpha), 0f);
            Theme.FillRounded(g, track, 13.4f, brush);
        }

        Theme.DrawRounded(g, track, 13.4f, _hovered && Enabled ? Color.FromArgb(100, 130, 150, 210) : Color.FromArgb(0x36, 0x41, 0x5E), 1f);

        if (Focused)
        {
            Theme.DrawRounded(g, new RectangleF(-1.2f, -1.2f, LogicalWidth + 2.4f, LogicalHeight + 2.4f), 15f, Theme.WithAlpha(Theme.AccentCyan, 140), 1.1f);
        }

        var knobX = 14f + (LogicalWidth - 28f) * _position;
        var cy = LogicalHeight / 2f;

        using (var shadow = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
        {
            g.FillEllipse(shadow, knobX - 9.4f, cy - 8.2f, 18.8f, 18.8f);
        }

        using (var knob = new SolidBrush(Enabled ? Color.White : Color.FromArgb(0xB0, 0xB8, 0xCC)))
        {
            g.FillEllipse(knob, knobX - 9.4f, cy - 9.4f, 18.8f, 18.8f);
        }

        if (!Enabled)
        {
            using var dim = new SolidBrush(Color.FromArgb(90, 0, 0, 0));
            Theme.FillRounded(g, track, 13.4f, dim);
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
        if (e.Button == MouseButtons.Left && Enabled)
        {
            Focus();
            Toggle();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (Enabled && e.KeyCode is Keys.Space or Keys.Enter)
        {
            Toggle();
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
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Stop();
            _timer.Dispose();
        }

        base.Dispose(disposing);
    }
}
