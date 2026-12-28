using RGBIcraft.Core;

namespace RGBIcraft.UI.Controls;

/// <summary>Campo de cor hexadecimal (#RRGGBB) com validação e aplicação imediata.</summary>
internal sealed class HexInput : Control
{
    private readonly TextBox _box;
    private RgbColor _lastValid = RgbColor.White;
    private bool _suppress;

    public event Action<RgbColor>? ColorChanged;

    public HexInput()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Surface;
        Loc.Bind(() => AccessibleName = Loc.T("Código de cor hexadecimal", "Hexadecimal color code"));

        _box = new TextBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = Theme.SurfaceDeep,
            ForeColor = Theme.TextPrimary,
            Font = new Font("Consolas", 10.5f, FontStyle.Regular, GraphicsUnit.Point),
            MaxLength = 7,
            TextAlign = HorizontalAlignment.Center,
            ShortcutsEnabled = true,
            Text = "#FFFFFF",
        };
        _box.GotFocus += (_, _) =>
        {
            _box.SelectAll();
            Invalidate();
        };
        _box.LostFocus += (_, _) =>
        {
            NormalizeText();
            Invalidate();
        };
        _box.KeyPress += OnBoxKeyPress;
        _box.KeyDown += OnBoxKeyDown;
        _box.TextChanged += OnBoxTextChanged;
        Controls.Add(_box);
        Size = new Size(96, 36);
    }

    public void SetColor(RgbColor color)
    {
        _lastValid = color;
        var hex = color.ToHex();
        if (_box.Text == hex)
        {
            return;
        }

        _suppress = true;
        _box.Text = hex;
        _suppress = false;
    }

    private void OnBoxKeyPress(object? sender, KeyPressEventArgs e)
    {
        if (char.IsControl(e.KeyChar) || e.KeyChar == '#')
        {
            return;
        }

        if (!Uri.IsHexDigit(e.KeyChar))
        {
            e.Handled = true;
        }
    }

    private void OnBoxTextChanged(object? sender, EventArgs e)
    {
        if (_suppress)
        {
            return;
        }

        var text = _box.Text;
        if (RgbColor.TryParseHex(text, out var parsed))
        {
            _lastValid = parsed;
            ColorChanged?.Invoke(parsed);
            Invalidate();
        }
    }

    private void OnBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            NormalizeText();
            e.SuppressKeyPress = true;
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Escape)
        {
            SetColor(_lastValid);
            e.SuppressKeyPress = true;
            e.Handled = true;
        }
    }

    private void NormalizeText()
    {
        var hex = _lastValid.ToHex();
        if (_box.Text == hex)
        {
            return;
        }

        _suppress = true;
        _box.Text = hex;
        _suppress = false;
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        var scale = Height / 36f;
        var padX = (int)Math.Round(7f * scale);
        var preferred = _box.PreferredHeight;
        var boxWidth = Math.Max(10, Width - padX * 2);
        _box.SetBounds(padX, Math.Max(0, (Height - preferred) / 2), boxWidth, preferred);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var scale = DeviceDpi / 96f;
        Theme.Prepare(g, scale);
        g.Clear(BackColor);

        var w = Width / scale;
        var h = Height / scale;
        var rect = new RectangleF(0.7f, 0.7f, w - 1.4f, h - 1.4f);
        Theme.FillRounded(g, rect, 10f, _box.Focused ? Color.FromArgb(0x0E, 0x13, 0x22) : Theme.SurfaceDeep);
        Theme.DrawRounded(g, rect, 10f, _box.Focused ? Theme.AccentViolet : Theme.Border, _box.Focused ? 1.6f : 1.1f);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _box.Enabled = Enabled;
        Invalidate();
    }
}
