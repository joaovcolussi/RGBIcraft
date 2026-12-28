using RGBIcraft.Core;

namespace RGBIcraft.UI.Controls;

internal sealed class ColorPalette : Control
{
    private const float Cell = 36f;
    private const float DotRadius = 14f;

    private RgbColor _activeColor = RgbColor.Black;
    private int _hoverIndex = -1;

    public int Columns { get; }
    public event Action<RgbColor>? ColorPicked;

    public ColorPalette(int columns = 12)
    {
        Columns = columns;
        var rows = (int)Math.Ceiling(Theme.QuickPalette.Length / (double)columns);
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Theme.Surface;
        TabStop = true;
        Size = new Size((int)(columns * Cell), (int)(rows * Cell));
        Loc.Bind(() => AccessibleName = Loc.T("Cores rápidas", "Quick colors"));
    }

    public void SetActiveColor(RgbColor color)
    {
        if (_activeColor != color)
        {
            _activeColor = color;
            Invalidate();
        }
    }

    private int HitTest(Point location, float scale)
    {
        var x = location.X / scale;
        var y = location.Y / scale;
        var col = (int)(x / Cell);
        var row = (int)(y / Cell);
        if (col < 0 || col >= Columns || row < 0)
        {
            return -1;
        }

        var index = row * Columns + col;
        if (index < 0 || index >= Theme.QuickPalette.Length)
        {
            return -1;
        }

        var cx = col * Cell + Cell / 2f;
        var cy = row * Cell + Cell / 2f;
        var dx = x - cx;
        var dy = y - cy;
        return dx * dx + dy * dy <= (DotRadius + 4f) * (DotRadius + 4f) ? index : -1;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Prepare(g, DeviceDpi / 96f);
        g.Clear(BackColor);

        for (var i = 0; i < Theme.QuickPalette.Length; i++)
        {
            var col = i % Columns;
            var row = i / Columns;
            var cx = col * Cell + Cell / 2f;
            var cy = row * Cell + Cell / 2f;
            var baseColor = Theme.QuickPalette[i];
            var color = Theme.ToColor(_activeColor);
            var isActive = baseColor.R == color.R && baseColor.G == color.G && baseColor.B == color.B;
            var hovered = i == _hoverIndex;
            var radius = DotRadius + (hovered ? 0.8f : 0f);

            // Anel de foco/hover.
            if (hovered)
            {
                using var halo = new Pen(Color.FromArgb(110, 255, 255, 255), 1.2f);
                g.DrawEllipse(halo, cx - radius - 3.2f, cy - radius - 3.2f, (radius + 3.2f) * 2f, (radius + 3.2f) * 2f);
            }

            // Sombra.
            using (var shadow = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
            {
                g.FillEllipse(shadow, cx - radius, cy - radius + 1.6f, radius * 2f, radius * 2f);
            }

            using (var brush = new SolidBrush(baseColor))
            {
                g.FillEllipse(brush, cx - radius, cy - radius, radius * 2f, radius * 2f);
            }

            // Brilho superior.
            using (var gloss = new SolidBrush(Color.FromArgb(50, 255, 255, 255)))
            {
                g.FillEllipse(gloss, cx - radius * 0.58f, cy - radius * 0.70f, radius * 0.95f, radius * 0.55f);
            }

            using (var border = new Pen(Color.FromArgb(40, 0, 0, 0), 1f))
            {
                g.DrawEllipse(border, cx - radius, cy - radius, radius * 2f, radius * 2f);
            }

            if (isActive)
            {
                using var ring = new Pen(Color.White, 1.8f);
                g.DrawEllipse(ring, cx - radius - 2.8f, cy - radius - 2.8f, (radius + 2.8f) * 2f, (radius + 2.8f) * 2f);
                var checkColor = Theme.LuminanceAdjustedText(baseColor);
                Icons.DrawCheck(g, new RectangleF(cx - 10f, cy - 10f, 20f, 20f), checkColor, 2.4f);
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = HitTest(e.Location, DeviceDpi / 96f);
        if (index != _hoverIndex)
        {
            _hoverIndex = index;
            Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverIndex != -1)
        {
            _hoverIndex = -1;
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
        var index = HitTest(e.Location, DeviceDpi / 96f);
        if (index >= 0)
        {
            ColorPicked?.Invoke(Theme.ToRgb(Theme.QuickPalette[index]));
        }
    }
}
