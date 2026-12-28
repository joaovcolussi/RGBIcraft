using System.Drawing.Drawing2D;
using RGBIcraft.Core;

namespace RGBIcraft.UI.Controls;

internal sealed class PowerControl : Control
{
    private const float LogicalWidth = 180f;
    private const float LogicalHeight = 36f;

    private readonly System.Windows.Forms.Timer _timer;
    private bool _checked;
    private float _position;
    private bool _hovered;

    public event Action<bool>? CheckedChanged;

    public bool Checked => _checked;

    public PowerControl()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Theme.Background;
        TabStop = true;
        Cursor = Cursors.Hand;
        Size = new Size(180, 36);
        Loc.Bind(() => AccessibleName = Loc.T("Ligar ou desligar as luzes", "Turn the lights on or off"));
        AccessibleRole = AccessibleRole.CheckButton;
        _timer = new System.Windows.Forms.Timer { Interval = 15 };
        _timer.Tick += OnTick;
    }

    public void SetCheckedSilent(bool value)
    {
        if (_checked == value)
        {
            return;
        }

        _checked = value;
        StartAnimation();
        Invalidate();
    }

    private void StartAnimation()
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
        const float delta = 0.2f;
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
        if (!Enabled)
        {
            return;
        }

        _checked = !_checked;
        StartAnimation();
        Invalidate();
        CheckedChanged?.Invoke(_checked);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Prepare(g, DeviceDpi / 96f);
        g.Clear(BackColor);

        var iconColor = !Enabled ? Theme.TextDim : _checked ? Theme.AccentCyan : Theme.TextMuted;
        Icons.DrawPowerIcon(g, new RectangleF(2f, 6f, 24f, 24f), iconColor);

        var labelColor = !Enabled ? Theme.TextDim : _checked || _hovered ? Theme.TextPrimary : Theme.TextSecondary;
        Theme.DrawText(
            g,
            _checked ? Loc.T("Luzes ligadas", "Lights on") : Loc.T("Luzes desligadas", "Lights off"),
            Theme.ButtonFont,
            labelColor,
            34f,
            8f,
            94f,
            20f,
            StringAlignment.Near,
            StringAlignment.Center,
            ellipsis: true);

        var track = new RectangleF(132f, 5f, 46f, 26f);
        Theme.FillRounded(g, track, 13f, Enabled ? Color.FromArgb(0x22, 0x2A, 0x41) : Color.FromArgb(0x1A, 0x20, 0x31));
        if (_position > 0.001f)
        {
            var alpha = (int)Math.Round(255 * _position);
            var from = Enabled ? Theme.AccentViolet : Theme.Mix(Theme.AccentViolet, Theme.Surface, 0.6);
            var to = Enabled ? Theme.AccentCyan : Theme.Mix(Theme.AccentCyan, Theme.Surface, 0.6);
            using var brush = new LinearGradientBrush(track, Theme.WithAlpha(from, alpha), Theme.WithAlpha(to, alpha), 0f);
            Theme.FillRounded(g, track, 13f, brush);
        }

        Theme.DrawRounded(g, track, 13f, Enabled && _hovered ? Color.FromArgb(105, 130, 150, 210) : Color.FromArgb(0x36, 0x41, 0x5E), 1f);

        if (Focused)
        {
            Theme.DrawRounded(g, new RectangleF(130.6f, 3.6f, 48.8f, 28.8f), 14.4f, Theme.WithAlpha(Theme.AccentCyan, 150), 1.1f);
        }

        var knobX = 146f + 18f * _position;
        const float cy = 18f;
        using (var shadow = new SolidBrush(Color.FromArgb(65, 0, 0, 0)))
        {
            g.FillEllipse(shadow, knobX - 9f, cy - 8f, 18f, 18f);
        }

        using (var knob = new SolidBrush(Enabled ? Color.White : Color.FromArgb(0x9A, 0xA5, 0xBD)))
        {
            g.FillEllipse(knob, knobX - 9f, cy - 9f, 18f, 18f);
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
        if (e.Button == MouseButtons.Left)
        {
            Focus();
            Toggle();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Space or Keys.Enter)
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
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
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
