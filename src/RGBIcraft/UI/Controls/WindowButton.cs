using RGBIcraft.Core;

namespace RGBIcraft.UI.Controls;

internal enum WindowButtonKind
{
    Minimize,
    Close,
}

internal sealed class WindowButton : Control
{
    private bool _hovered;
    private bool _pressed;

    public WindowButtonKind Kind { get; }
    public event Action? Clicked;

    public WindowButton(WindowButtonKind kind)
    {
        Kind = kind;
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Background;
        Size = new Size(36, 32);
        TabStop = false;
        Cursor = Cursors.Hand;
        Loc.Bind(() => AccessibleName = kind == WindowButtonKind.Close ? Loc.T("Fechar", "Close") : Loc.T("Minimizar", "Minimize"));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var scale = DeviceDpi / 96f;
        Theme.Prepare(g, scale);
        g.Clear(BackColor);

        var w = Width / scale;
        var h = Height / scale;
        var rect = new RectangleF(0.5f, 0.5f, w - 1f, h - 1f);

        if (_hovered)
        {
            var fill = Kind == WindowButtonKind.Close
                ? _pressed ? Color.FromArgb(0xB8, 0x2C, 0x44) : Color.FromArgb(0xD9, 0x38, 0x50)
                : _pressed ? Color.FromArgb(0x1C, 0x24, 0x3A) : Color.FromArgb(0x17, 0x1E, 0x30);
            Theme.FillRounded(g, rect, 9f, fill);
        }

        var iconColor = Kind == WindowButtonKind.Close && _hovered ? Color.White : Theme.TextSecondary;
        if (Kind == WindowButtonKind.Close)
        {
            Icons.DrawClose(g, rect, iconColor);
        }
        else
        {
            Icons.DrawMinimize(g, rect, iconColor);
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
        if (e.Button == MouseButtons.Left)
        {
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
        if (ClientRectangle.Contains(e.Location))
        {
            Clicked?.Invoke();
        }
    }
}
