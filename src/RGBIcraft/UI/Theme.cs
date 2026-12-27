using System.Drawing.Drawing2D;
using System.Drawing.Text;
using RGBIcraft.Core;

namespace RGBIcraft.UI;

internal static class Theme
{
    // Paleta principal.
    public static readonly Color Background = Color.FromArgb(0x08, 0x0A, 0x11);
    public static readonly Color SidebarTop = Color.FromArgb(0x0D, 0x11, 0x20);
    public static readonly Color SidebarBottom = Color.FromArgb(0x09, 0x0C, 0x16);
    public static readonly Color Surface = Color.FromArgb(0x10, 0x15, 0x22);
    public static readonly Color SurfaceHover = Color.FromArgb(0x15, 0x1B, 0x2C);
    public static readonly Color SurfaceRaised = Color.FromArgb(0x17, 0x1E, 0x31);
    public static readonly Color SurfaceDeep = Color.FromArgb(0x0C, 0x10, 0x1B);
    public static readonly Color Border = Color.FromArgb(0x21, 0x29, 0x3E);
    public static readonly Color BorderSoft = Color.FromArgb(0x1A, 0x21, 0x34);
    public static readonly Color BorderStrong = Color.FromArgb(0x31, 0x3C, 0x5A);
    public static readonly Color TextPrimary = Color.FromArgb(0xF4, 0xF6, 0xFC);
    public static readonly Color TextSecondary = Color.FromArgb(0xA8, 0xB2, 0xCB);
    public static readonly Color TextMuted = Color.FromArgb(0x70, 0x7B, 0x98);
    public static readonly Color TextDim = Color.FromArgb(0x53, 0x5E, 0x7A);
    public static readonly Color AccentViolet = Color.FromArgb(0x7C, 0x5C, 0xFF);
    public static readonly Color AccentCyan = Color.FromArgb(0x22, 0xD3, 0xEE);
    public static readonly Color AccentBlue = Color.FromArgb(0x3B, 0x9C, 0xFF);
    public static readonly Color Success = Color.FromArgb(0x3D, 0xDC, 0x97);
    public static readonly Color Warning = Color.FromArgb(0xFF, 0xC8, 0x57);
    public static readonly Color Danger = Color.FromArgb(0xFF, 0x5C, 0x7A);

    public static readonly Color[] QuickPalette =
    [
        Rgb(0xFF, 0x4D, 0x6D),
        Rgb(0xFF, 0x7A, 0x45),
        Rgb(0xFF, 0xC5, 0x3D),
        Rgb(0x7B, 0xE8, 0x6B),
        Rgb(0x21, 0xD4, 0xA7),
        Rgb(0x22, 0xD3, 0xEE),
        Rgb(0x3B, 0x9C, 0xFF),
        Rgb(0x6D, 0x5D, 0xFB),
        Rgb(0xB0, 0x5C, 0xFF),
        Rgb(0xFF, 0x5C, 0xC8),
        Rgb(0xFF, 0xFF, 0xFF),
        Rgb(0xFF, 0xB3, 0x8A),
    ];

    private static readonly string UiFamily = HasFamily("Segoe UI") ? "Segoe UI" : "Tahoma";
    private static readonly string SemiFamily = HasFamily("Segoe UI Semibold") ? "Segoe UI Semibold" : UiFamily;
    private static readonly FontStyle SemiStyle = HasFamily("Segoe UI Semibold") ? FontStyle.Regular : FontStyle.Bold;
    private static readonly string MonoFamily = HasFamily("Consolas") ? "Consolas" : "Courier New";

    public static readonly Font LogoFont = Px(UiFamily, 20f, FontStyle.Bold);
    public static readonly Font H1 = Px(SemiFamily, 27f, SemiStyle);
    public static readonly Font H2 = Px(SemiFamily, 18f, SemiStyle);
    public static readonly Font CardTitle = Px(SemiFamily, 16f, SemiStyle);
    public static readonly Font Hero = Px(SemiFamily, 20f, SemiStyle);
    public static readonly Font Body = Px(UiFamily, 13f);
    public static readonly Font BodyStrong = Px(SemiFamily, 13f, SemiStyle);
    public static readonly Font Small = Px(UiFamily, 12f);
    public static readonly Font SmallStrong = Px(SemiFamily, 12f, SemiStyle);
    public static readonly Font Tiny = Px(SemiFamily, 10.5f, SemiStyle);
    public static readonly Font Micro = Px(SemiFamily, 9.5f, SemiStyle);
    public static readonly Font Value = Px(SemiFamily, 15f, SemiStyle);
    public static readonly Font ValueLarge = Px(SemiFamily, 23f, SemiStyle);
    public static readonly Font Mono = Px(MonoFamily, 14f);
    public static readonly Font ButtonFont = Px(SemiFamily, 12.5f, SemiStyle);
    public static readonly Font ChipFont = Px(SemiFamily, 12f, SemiStyle);

    public static Color Rgb(int r, int g, int b) => Color.FromArgb(r, g, b);

    public static Color WithAlpha(Color color, int alpha) =>
        Color.FromArgb(Math.Clamp(alpha, 0, 255), color.R, color.G, color.B);

    public static Color Lighten(Color color, double amount) =>
        Color.FromArgb(color.A, BlendChannel(color.R, 255, amount), BlendChannel(color.G, 255, amount), BlendChannel(color.B, 255, amount));

    public static Color Darken(Color color, double amount) =>
        Color.FromArgb(color.A, BlendChannel(color.R, 0, amount), BlendChannel(color.G, 0, amount), BlendChannel(color.B, 0, amount));

    public static Color Mix(Color a, Color b, double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return Color.FromArgb(
            (int)Math.Round(a.A + (b.A - a.A) * t),
            (int)Math.Round(a.R + (b.R - a.R) * t),
            (int)Math.Round(a.G + (b.G - a.G) * t),
            (int)Math.Round(a.B + (b.B - a.B) * t));
    }

    public static Color ToColor(RgbColor color) => Color.FromArgb(color.R, color.G, color.B);

    public static RgbColor ToRgb(Color color) => new(color.R, color.G, color.B);

    public static Color LuminanceAdjustedText(Color background)
    {
        var luminance = (0.2126 * background.R + 0.7152 * background.G + 0.0722 * background.B) / 255.0;
        return luminance > 0.62 ? Color.FromArgb(16, 18, 28) : Color.White;
    }

    private static int BlendChannel(int from, int to, double amount) =>
        Math.Clamp((int)Math.Round(from + (to - from) * amount), 0, 255);

    private static bool HasFamily(string name)
    {
        try
        {
            return FontFamily.Families.Any(f => f.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }
        catch
        {
            return false;
        }
    }

    private static Font Px(string family, float size, FontStyle style = FontStyle.Regular)
    {
        try
        {
            return new Font(family, size, style, GraphicsUnit.Pixel);
        }
        catch
        {
            return new Font(FontFamily.GenericSansSerif, size, style, GraphicsUnit.Pixel);
        }
    }

    public static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        var r = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f);
        if (r <= 0.01f)
        {
            path.AddRectangle(rect);
            return path;
        }

        var d = r * 2f;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillRounded(Graphics g, RectangleF rect, float radius, Color color)
    {
        using var path = RoundedRect(rect, radius);
        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
    }

    public static void FillRounded(Graphics g, RectangleF rect, float radius, Brush brush)
    {
        using var path = RoundedRect(rect, radius);
        g.FillPath(brush, path);
    }

    public static void DrawRounded(Graphics g, RectangleF rect, float radius, Color color, float width = 1f)
    {
        using var path = RoundedRect(rect, radius);
        using var pen = new Pen(color, width) { LineJoin = LineJoin.Round };
        g.DrawPath(pen, path);
    }

    public static void DrawRounded(Graphics g, RectangleF rect, float radius, Pen pen)
    {
        using var path = RoundedRect(rect, radius);
        g.DrawPath(pen, path);
    }

    public static void FillLinearGradient(Graphics g, RectangleF rect, float radius, Color from, Color to, float angleDegrees = 0f)
    {
        using var path = RoundedRect(rect, radius);
        using var brush = new LinearGradientBrush(rect, from, to, angleDegrees);
        g.FillPath(brush, path);
    }

    public static void DrawText(
        Graphics g,
        string text,
        Font font,
        Color color,
        float x,
        float y,
        float width,
        float height,
        StringAlignment horizontal = StringAlignment.Near,
        StringAlignment vertical = StringAlignment.Near,
        bool wrap = false,
        bool ellipsis = false)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        using var brush = new SolidBrush(color);
        var format = wrap || ellipsis ? new StringFormat() : (StringFormat)StringFormat.GenericTypographic.Clone();
        format.Alignment = horizontal;
        format.LineAlignment = vertical;
        format.Trimming = ellipsis ? StringTrimming.EllipsisCharacter : StringTrimming.None;
        if (!wrap)
        {
            format.FormatFlags |= StringFormatFlags.NoWrap;
        }

        try
        {
            g.DrawString(text, font, brush, new RectangleF(x, y, width, height), format);
        }
        finally
        {
            format.Dispose();
        }
    }

    public static SizeF MeasureText(Graphics g, string text, Font font)
    {
        using var format = StringFormat.GenericTypographic;
        return g.MeasureString(text, font, int.MaxValue, format);
    }

    public static void DrawRadialGlow(Graphics g, RectangleF rect, Color center, Color edge)
    {
        using var path = new GraphicsPath();
        path.AddEllipse(rect);
        using var brush = new PathGradientBrush(path)
        {
            CenterColor = center,
            SurroundColors = [edge],
            CenterPoint = new PointF(rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f),
        };
        g.FillPath(brush, path);
    }

    public static void Prepare(Graphics g, float scale)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        if (Math.Abs(scale - 1f) > 0.001f)
        {
            g.ScaleTransform(scale, scale);
        }
    }

    public static GraphicsPath BoltPath(float cx, float cy, float unit)
    {
        // Mesmas proporções do ícone do app.
        var points = new PointF[]
        {
            new(cx + (57 - 50) * unit, cy + (4 - 50) * unit),
            new(cx + (20 - 50) * unit, cy + (56 - 50) * unit),
            new(cx + (45 - 50) * unit, cy + (56 - 50) * unit),
            new(cx + (36 - 50) * unit, cy + (96 - 50) * unit),
            new(cx + (80 - 50) * unit, cy + (40 - 50) * unit),
            new(cx + (54 - 50) * unit, cy + (40 - 50) * unit),
            new(cx + (72 - 50) * unit, cy + (4 - 50) * unit),
        };
        var path = new GraphicsPath();
        path.AddPolygon(points);
        return path;
    }
}
