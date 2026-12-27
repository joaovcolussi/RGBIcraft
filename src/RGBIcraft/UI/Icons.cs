using System.Drawing.Drawing2D;
using RGBIcraft.Core;

namespace RGBIcraft.UI;

internal static class Icons
{
    public static void DrawBolt(Graphics g, RectangleF rect, Color color)
    {
        var unit = Math.Min(rect.Width, rect.Height) / 100f;
        var cx = rect.X + rect.Width / 2f;
        var cy = rect.Y + rect.Height / 2f;
        using var path = Theme.BoltPath(cx, cy, unit);
        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
    }

    public static void DrawLogo(Graphics g, RectangleF rect, float radius)
    {
        using (var brush = new LinearGradientBrush(rect, Theme.AccentViolet, Theme.AccentCyan, 52f))
        {
            Theme.FillRounded(g, rect, radius, brush);
        }

        // Brilho superior.
        var highlight = new RectangleF(rect.X + rect.Width * 0.12f, rect.Y + rect.Height * 0.08f, rect.Width * 0.55f, rect.Height * 0.32f);
        using (var path = Theme.RoundedRect(highlight, highlight.Height / 2f))
        using (var brush = new SolidBrush(Color.FromArgb(34, 255, 255, 255)))
        {
            g.FillPath(brush, path);
        }

        using var pen = new Pen(Color.FromArgb(74, 255, 255, 255), 1.2f);
        Theme.DrawRounded(g, rect, radius, pen);

        var boltSize = rect.Width * 0.62f;
        var boltRect = new RectangleF(
            rect.X + (rect.Width - boltSize) / 2f + rect.Width * 0.01f,
            rect.Y + (rect.Height - boltSize) / 2f,
            boltSize,
            boltSize);
        var shadowRect = boltRect;
        shadowRect.Offset(0, rect.Height * 0.035f);
        DrawBolt(g, shadowRect, Color.FromArgb(48, 8, 10, 30));

        DrawBolt(g, boltRect, Color.White);
    }

    public static void DrawEffectIcon(Graphics g, EffectMode mode, RectangleF rect, bool active)
    {
        var scale = Math.Min(rect.Width, rect.Height) / 24f;
        var ox = rect.X + (rect.Width - 24f * scale) / 2f;
        var oy = rect.Y + (rect.Height - 24f * scale) / 2f;
        float X(float v) => ox + v * scale;
        float Y(float v) => oy + v * scale;
        float Px(float v) => v * scale;

        var violet = active ? Theme.AccentViolet : Theme.Mix(Theme.AccentViolet, Theme.TextMuted, 0.48);
        var cyan = active ? Theme.AccentCyan : Theme.Mix(Theme.AccentCyan, Theme.TextMuted, 0.48);

        switch (mode)
        {
            case EffectMode.Solid:
            {
                using var brush = new SolidBrush(violet);
                g.FillEllipse(brush, X(5.2f), Y(5.2f), Px(13.6f), Px(13.6f));
                using var glow = new Pen(Theme.WithAlpha(violet, active ? 70 : 35), Px(1.4f));
                g.DrawEllipse(glow, X(2.8f), Y(2.8f), Px(18.4f), Px(18.4f));
                break;
            }

            case EffectMode.Gradient:
            {
                var circle = new RectangleF(X(4.8f), Y(4.8f), Px(14.4f), Px(14.4f));
                using var brush = new LinearGradientBrush(circle, violet, cyan, 45f);
                g.FillEllipse(brush, circle);
                using var highlight = new Pen(Color.FromArgb(active ? 110 : 55, 255, 255, 255), Px(1.2f));
                g.DrawArc(highlight, X(5.6f), Y(5.6f), Px(12.8f), Px(12.8f), 195, 95);
                break;
            }

            case EffectMode.Rainbow:
            {
                for (var i = 0; i < 6; i++)
                {
                    var color = Theme.ToColor(RgbColor.FromHsv(i / 6.0, 0.82, 1.0));
                    if (!active)
                    {
                        color = Theme.Mix(color, Theme.TextMuted, 0.48);
                    }

                    using var pen = new Pen(color, Px(3.1f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                    g.DrawArc(pen, X(5f), Y(5f), Px(14f), Px(14f), -88 + i * 60, 50);
                }

                break;
            }

            case EffectMode.Breathing:
            {
                using var outer = new Pen(Theme.WithAlpha(violet, active ? 82 : 45), Px(1.5f));
                g.DrawEllipse(outer, X(3.2f), Y(3.2f), Px(17.6f), Px(17.6f));
                using var middle = new Pen(Theme.WithAlpha(violet, active ? 150 : 75), Px(1.8f));
                g.DrawEllipse(middle, X(6.2f), Y(6.2f), Px(11.6f), Px(11.6f));
                using var inner = new SolidBrush(violet);
                g.FillEllipse(inner, X(9.2f), Y(9.2f), Px(5.6f), Px(5.6f));
                break;
            }

            case EffectMode.Wave:
            {
                using var path = new GraphicsPath();
                var points = new List<PointF>();
                for (var i = 0; i <= 32; i++)
                {
                    var t = i / 32f;
                    var x = 4f + t * 16f;
                    var y = 12f - (float)(Math.Sin(t * Math.PI * 3f) * 5.2);
                    points.Add(new PointF(X(x), Y(y)));
                }
                path.AddCurve(points.ToArray(), 0.45f);
                using var pen = new Pen(active ? Theme.AccentCyan : cyan, Px(2.3f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawPath(pen, path);
                using var pen2 = new Pen(Theme.WithAlpha(violet, active ? 175 : 80), Px(1.6f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawLine(pen2, X(4f), Y(17.2f), X(20f), Y(17.2f));
                break;
            }

            case EffectMode.Comet:
            {
                var tail = new (float X, float Y, float R, int A)[]
                {
                    (8.6f, 16.2f, 1.1f, 70),
                    (11.3f, 14.2f, 1.55f, 120),
                    (14.2f, 12.0f, 2.1f, 185),
                };
                foreach (var dot in tail)
                {
                    using var brush = new SolidBrush(Theme.WithAlpha(active ? Theme.AccentViolet : violet, active ? dot.A : dot.A * 2 / 3));
                    g.FillEllipse(brush, X(dot.X - dot.R), Y(dot.Y - dot.R), Px(dot.R * 2), Px(dot.R * 2));
                }

                using var head = new SolidBrush(active ? Theme.AccentCyan : cyan);
                g.FillEllipse(head, X(15.2f), Y(7.6f), Px(5.2f), Px(5.2f));
                using var spark = new Pen(Color.FromArgb(active ? 150 : 70, 255, 255, 255), Px(1f));
                g.DrawLine(spark, X(16.2f), Y(8.6f), X(17.8f), Y(8.6f));
                break;
            }

            case EffectMode.Custom:
            {
                var swatches = new[]
                {
                    (5.0f, 5.0f, Theme.AccentViolet),
                    (13.2f, 5.0f, Theme.AccentCyan),
                    (5.0f, 13.2f, Theme.Success),
                    (13.2f, 13.2f, Theme.Rgb(0xFF, 0x9F, 0x43)),
                };
                foreach (var (sx, sy, baseColor) in swatches)
                {
                    var color = active ? baseColor : Theme.Mix(baseColor, Theme.TextMuted, 0.48);
                    Theme.FillRounded(g, new RectangleF(X(sx), Y(sy), Px(6f), Px(6f)), Px(1.8f), color);
                }

                break;
            }
        }
    }

    public static void DrawNavIcon(Graphics g, int kind, RectangleF rect, Color color)
    {
        var scale = Math.Min(rect.Width, rect.Height) / 24f;
        var ox = rect.X + (rect.Width - 24f * scale) / 2f;
        var oy = rect.Y + (rect.Height - 24f * scale) / 2f;
        float X(float v) => ox + v * scale;
        float Y(float v) => oy + v * scale;
        float Px(float v) => v * scale;

        if (kind == 0)
        {
            // Sol / iluminação.
            using var pen = new Pen(color, Px(1.9f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawEllipse(pen, X(8.2f), Y(8.2f), Px(7.6f), Px(7.6f));
            for (var i = 0; i < 8; i++)
            {
                var angle = i * Math.PI / 4.0;
                var x1 = 12f + (float)Math.Cos(angle) * 6.9f;
                var y1 = 12f + (float)Math.Sin(angle) * 6.9f;
                var x2 = 12f + (float)Math.Cos(angle) * 9.2f;
                var y2 = 12f + (float)Math.Sin(angle) * 9.2f;
                g.DrawLine(pen, X(x1), Y(y1), X(x2), Y(y2));
            }
        }
        else
        {
            // Controles deslizantes.
            using var pen = new Pen(color, Px(1.9f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(pen, X(4f), Y(7f), X(20f), Y(7f));
            g.DrawLine(pen, X(4f), Y(12f), X(20f), Y(12f));
            g.DrawLine(pen, X(4f), Y(17f), X(20f), Y(17f));
            using var fill = new SolidBrush(color);
            g.FillEllipse(fill, X(7.2f), Y(4.5f), Px(5f), Px(5f));
            g.FillEllipse(fill, X(12.8f), Y(9.5f), Px(5f), Px(5f));
            g.FillEllipse(fill, X(8.8f), Y(14.5f), Px(5f), Px(5f));
        }
    }

    public static void DrawPowerIcon(Graphics g, RectangleF rect, Color color)
    {
        var scale = Math.Min(rect.Width, rect.Height) / 24f;
        var ox = rect.X + (rect.Width - 24f * scale) / 2f;
        var oy = rect.Y + (rect.Height - 24f * scale) / 2f;
        float X(float v) => ox + v * scale;
        float Y(float v) => oy + v * scale;
        float Px(float v) => v * scale;

        using var pen = new Pen(color, Px(2.1f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawArc(pen, X(4.2f), Y(4.8f), Px(15.6f), Px(15.6f), -52, 284);
        g.DrawLine(pen, X(12f), Y(3.4f), X(12f), Y(11f));
    }

    public static void DrawCheck(Graphics g, RectangleF rect, Color color, float width = 2f)
    {
        var scale = Math.Min(rect.Width, rect.Height) / 24f;
        var ox = rect.X + (rect.Width - 24f * scale) / 2f;
        var oy = rect.Y + (rect.Height - 24f * scale) / 2f;
        using var pen = new Pen(color, width * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        g.DrawLines(pen, new[]
        {
            new PointF(ox + 5.5f * scale, oy + 12.3f * scale),
            new PointF(ox + 10.2f * scale, oy + 17f * scale),
            new PointF(ox + 18.5f * scale, oy + 7.5f * scale),
        });
    }

    public static void DrawMinimize(Graphics g, RectangleF rect, Color color)
    {
        using var pen = new Pen(color, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        var cy = rect.Y + rect.Height / 2f;
        g.DrawLine(pen, rect.X + 10f, cy, rect.Right - 10f, cy);
    }

    public static void DrawClose(Graphics g, RectangleF rect, Color color)
    {
        using var pen = new Pen(color, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        var x1 = rect.X + 11f;
        var x2 = rect.Right - 11f;
        var y1 = rect.Y + 11f;
        var y2 = rect.Bottom - 11f;
        g.DrawLine(pen, x1, y1, x2, y2);
        g.DrawLine(pen, x2, y1, x1, y2);
    }

    public static void DrawInfo(Graphics g, RectangleF rect, Color color)
    {
        var scale = Math.Min(rect.Width, rect.Height) / 24f;
        var ox = rect.X + (rect.Width - 24f * scale) / 2f;
        var oy = rect.Y + (rect.Height - 24f * scale) / 2f;
        using var pen = new Pen(color, 1.8f * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawEllipse(pen, ox + 3.5f * scale, oy + 3.5f * scale, 17f * scale, 17f * scale);
        using var brush = new SolidBrush(color);
        g.FillEllipse(brush, ox + 11f * scale, oy + 7.2f * scale, 2.2f * scale, 2.2f * scale);
        g.DrawLine(pen, ox + 12f * scale, oy + 11f * scale, ox + 12f * scale, oy + 16.8f * scale);
    }

    public static void DrawLock(Graphics g, RectangleF rect, Color color)
    {
        var scale = Math.Min(rect.Width, rect.Height) / 24f;
        var ox = rect.X + (rect.Width - 24f * scale) / 2f;
        var oy = rect.Y + (rect.Height - 24f * scale) / 2f;
        float X(float v) => ox + v * scale;
        float Y(float v) => oy + v * scale;
        float Px(float v) => v * scale;
        using var pen = new Pen(color, 1.9f * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var fill = new SolidBrush(color);
        Theme.FillRounded(g, new RectangleF(X(5.8f), Y(10.5f), Px(12.4f), Px(9.5f)), Px(2.6f), fill);
        g.DrawArc(pen, X(8.2f), Y(4.6f), Px(7.6f), Px(10f), 180, 180);
    }
}
