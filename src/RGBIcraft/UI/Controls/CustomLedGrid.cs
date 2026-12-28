using RGBIcraft.Core;

namespace RGBIcraft.UI.Controls;

/// <summary>Grade clicável com as cores dos 30 LEDs na ordem do controlador.</summary>
internal sealed class CustomLedGrid : Control
{
    private const int Columns = 10;
    private const float Cell = 28f;
    private const float Swatch = 24f;

    private RgbColor[] _colors = LightingSettings.CreateDefaultCustomColors();
    private int _selectedIndex;
    private int _hoverIndex = -1;

    public int SelectedIndex => _selectedIndex;
    public event Action<int>? SelectedIndexChanged;

    public CustomLedGrid()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Theme.Surface;
        TabStop = true;
        Size = new Size(276, 80);
        Loc.Bind(() => AccessibleName = Loc.T("Cores dos 30 LEDs", "Colors of the 30 LEDs"));
    }

    public void SetColors(RgbColor[] colors)
    {
        _colors = (RgbColor[])colors.Clone();
        Invalidate();
    }

    public void SetSelectedIndexSilent(int index)
    {
        _selectedIndex = Math.Clamp(index, 0, Effects.LedCount - 1);
        Invalidate();
    }

    private int HitTest(Point location, float scale)
    {
        var x = location.X / scale;
        var y = location.Y / scale;
        var col = (int)(x / Cell);
        var row = (int)(y / Cell);
        if (col < 0 || col >= Columns || row < 0 || row >= 3)
        {
            return -1;
        }

        var index = row * Columns + col;
        return index is >= 0 and < Effects.LedCount ? index : -1;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Prepare(g, DeviceDpi / 96f);
        g.Clear(BackColor);

        for (var i = 0; i < Effects.LedCount; i++)
        {
            var col = i % Columns;
            var row = i / Columns;
            var rect = new RectangleF(col * Cell + 2f, row * Cell + 2f, Swatch, Swatch);
            var color = Theme.ToColor(i < _colors.Length ? _colors[i] : RgbColor.Black);
            var selected = i == _selectedIndex;
            var hovered = i == _hoverIndex;

            Theme.FillRounded(g, rect, 6.5f, color);

            // Brilho sutil no topo para dar volume.
            var gloss = new RectangleF(rect.X + 2f, rect.Y + 1.5f, rect.Width - 4f, rect.Height * 0.42f);
            using (var shine = new SolidBrush(Color.FromArgb(34, 255, 255, 255)))
            {
                Theme.FillRounded(g, gloss, 4f, shine);
            }

            if (selected)
            {
                Theme.DrawRounded(g, RectangleF.Inflate(rect, 2.2f, 2.2f), 8.4f, Color.White, 2f);
            }
            else
            {
                Theme.DrawRounded(g, rect, 6.5f, hovered ? Color.FromArgb(150, 255, 255, 255) : Color.FromArgb(60, 0, 0, 0), hovered ? 1.3f : 1f);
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
            _selectedIndex = index;
            Invalidate();
            SelectedIndexChanged?.Invoke(index);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var index = _selectedIndex;
        index = e.KeyCode switch
        {
            Keys.Left => index % Columns == 0 ? index : index - 1,
            Keys.Right => index % Columns == Columns - 1 || index == Effects.LedCount - 1 ? index : index + 1,
            Keys.Up => index >= Columns ? index - Columns : index,
            Keys.Down => index + Columns < Effects.LedCount ? index + Columns : index,
            _ => index,
        };
        if (index != _selectedIndex)
        {
            _selectedIndex = index;
            Invalidate();
            SelectedIndexChanged?.Invoke(index);
            e.Handled = true;
        }
    }
}
