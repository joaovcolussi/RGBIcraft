using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using RGBIcraft.Core;

namespace RGBIcraft.UI.Controls;

/// <summary>Prévia ao vivo da placa: 30 LEDs no contorno, ventoinhas e brilho do efeito.</summary>
internal sealed class PreviewPanel : Control
{
    private const float LogicalWidth = 896f;
    private const float LogicalHeight = 204f;

    private static readonly RectangleF CardRect = new(0.6f, 0.6f, 894.8f, 202.8f);
    private static readonly RectangleF BodyRect = new(224f, 48f, 448f, 124f);
    private static readonly PointF[] LedPoints = BuildLedPoints();
    private static readonly PointF[] FanCenters = [new(352f, 110f), new(544f, 110f)];

    private readonly System.Windows.Forms.Timer _timer;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly LightingSettings _settings;
    private double _phaseStart;
    private EffectMode _shownMode;
    private bool _shownPower;
    private int _hoverLed = -1;
    private int _selectedLed;
    private bool _previewActive = true;

    public event Action<int>? LedClicked;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedLed
    {
        get => _selectedLed;
        set
        {
            if (_selectedLed != value)
            {
                _selectedLed = Math.Clamp(value, 0, Effects.LedCount - 1);
                Invalidate();
            }
        }
    }

    public PreviewPanel(LightingSettings settings)
    {
        _settings = settings;
        _shownMode = settings.Mode;
        _shownPower = settings.Power;

        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Background;
        Size = new Size(896, 204);
        Loc.Bind(() => AccessibleName = Loc.T("Prévia da iluminação", "Lighting preview"));

        _timer = new System.Windows.Forms.Timer { Interval = 40 };
        _timer.Tick += (_, _) =>
        {
            if (Visible && _previewActive)
            {
                Invalidate();
            }
        };
    }

    public void UpdateSettings()
    {
        if (_shownMode != _settings.Mode || (!_shownPower && _settings.Power))
        {
            _phaseStart = _clock.Elapsed.TotalSeconds;
        }

        _shownMode = _settings.Mode;
        _shownPower = _settings.Power;
        UpdateTimer();
        Invalidate();
    }

    public void SetPreviewActive(bool active)
    {
        _previewActive = active;
        UpdateTimer();
        if (active)
        {
            Invalidate();
        }
    }

    private void UpdateTimer()
    {
        var shouldRun = IsHandleCreated && !IsDisposed && Visible && _previewActive && _settings.Power && EffectCatalog.IsAnimated(_settings.Mode);
        if (_timer.Enabled != shouldRun)
        {
            _timer.Enabled = shouldRun;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdateTimer();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        UpdateTimer();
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

    private static PointF[] BuildLedPoints()
    {
        var rect = RectangleF.Inflate(BodyRect, -4f, -4f);
        const float radius = 23f;
        var count = Effects.LedCount;
        var straightW = rect.Width - 2f * radius;
        var straightH = rect.Height - 2f * radius;
        var arc = Math.PI * radius / 2.0;
        var total = 2.0 * straightW + 2.0 * straightH + 4.0 * arc;
        var result = new PointF[count];

        for (var i = 0; i < count; i++)
        {
            var d = total * i / count;
            result[i] = PointOnRoundedRect(rect, radius, straightW, straightH, arc, d);
        }

        return result;
    }

    private static PointF PointOnRoundedRect(RectangleF r, float radius, float straightW, float straightH, double arc, double distance)
    {
        // Começa no início da aresta superior e segue no sentido horário.
        var remaining = distance;
        if (remaining <= straightW)
        {
            return new PointF(r.X + radius + (float)remaining, r.Y);
        }

        remaining -= straightW;
        if (remaining <= arc)
        {
            var angle = -Math.PI / 2.0 + remaining / arc * (Math.PI / 2.0);
            return new PointF(r.Right - radius + (float)Math.Cos(angle) * radius, r.Y + radius + (float)Math.Sin(angle) * radius);
        }

        remaining -= arc;
        if (remaining <= straightH)
        {
            return new PointF(r.Right, r.Y + radius + (float)remaining);
        }

        remaining -= straightH;
        if (remaining <= arc)
        {
            var angle = remaining / arc * (Math.PI / 2.0);
            return new PointF(r.Right - radius + (float)Math.Cos(angle) * radius, r.Bottom - radius + (float)Math.Sin(angle) * radius);
        }

        remaining -= arc;
        if (remaining <= straightW)
        {
            return new PointF(r.Right - radius - (float)remaining, r.Bottom);
        }

        remaining -= straightW;
        if (remaining <= arc)
        {
            var angle = Math.PI / 2.0 + remaining / arc * (Math.PI / 2.0);
            return new PointF(r.X + radius + (float)Math.Cos(angle) * radius, r.Bottom - radius + (float)Math.Sin(angle) * radius);
        }

        remaining -= arc;
        if (remaining <= straightH)
        {
            return new PointF(r.X, r.Bottom - radius - (float)remaining);
        }

        remaining -= straightH;
        if (remaining > arc)
        {
            remaining = arc;
        }

        var finalAngle = Math.PI + remaining / arc * (Math.PI / 2.0);
        return new PointF(r.X + radius + (float)Math.Cos(finalAngle) * radius, r.Y + radius + (float)Math.Sin(finalAngle) * radius);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Prepare(g, DeviceDpi / 96f);
        g.Clear(BackColor);

        var elapsed = Math.Max(0.0, _clock.Elapsed.TotalSeconds - _phaseStart);
        var pixels = Effects.Render(_settings, elapsed);
        var (avg, avgLum) = AverageColor(pixels, _settings.Power);

        // Fundo do cartão.
        using (var cardPath = Theme.RoundedRect(CardRect, 18f))
        {
            g.SetClip(cardPath);
            using (var background = new LinearGradientBrush(CardRect, Color.FromArgb(0x15, 0x1C, 0x2F), Color.FromArgb(0x0B, 0x0F, 0x1B), 24f))
            {
                g.FillRectangle(background, CardRect);
            }

            Theme.DrawRadialGlow(g, new RectangleF(640f, -150f, 420f, 300f), Color.FromArgb(28, Theme.AccentViolet), Color.FromArgb(0, Theme.AccentViolet));
            Theme.DrawRadialGlow(g, new RectangleF(-80f, 70f, 380f, 260f), Color.FromArgb(16, Theme.AccentCyan), Color.FromArgb(0, Theme.AccentCyan));

            if (_settings.Power)
            {
                var glow = RectangleF.Inflate(BodyRect, 120f, 66f);
                Theme.DrawRadialGlow(g, glow, Color.FromArgb(38, avg), Color.FromArgb(0, avg));
            }

            DrawGpu(g, pixels, avg, avgLum, elapsed);
            DrawBadges(g);
        }

        g.ResetClip();
        Theme.DrawRounded(g, CardRect, 18f, Theme.Border, 1.2f);
    }

    private void DrawGpu(Graphics g, RgbColor[] pixels, Color avg, double avgLum, double elapsed)
    {
        // Sombra sob a placa.
        using (var shadow = new SolidBrush(Color.FromArgb(95, 0, 0, 0)))
        {
            g.FillEllipse(shadow, BodyRect.X + 26f, BodyRect.Bottom - 4f, BodyRect.Width - 52f, 22f);
        }

        // Trilho dos LEDs.
        var power = _settings.Power;
        if (power)
        {
            for (var i = 0; i < Effects.LedCount; i++)
            {
                var a = LedPoints[i];
                var b = LedPoints[(i + 1) % Effects.LedCount];
                var segmentColor = Theme.Mix(Theme.ToColor(pixels[i]), Theme.ToColor(pixels[(i + 1) % Effects.LedCount]), 0.5);
                using var segmentPen = new Pen(Theme.WithAlpha(segmentColor, 105), 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawLine(segmentPen, a, b);
            }
        }
        else
        {
            using var segmentPen = new Pen(Color.FromArgb(45, 0x60, 0x6D, 0x8E), 2.2f);
            for (var i = 0; i < Effects.LedCount; i++)
            {
                g.DrawLine(segmentPen, LedPoints[i], LedPoints[(i + 1) % Effects.LedCount]);
            }
        }

        // Corpo da placa.
        using (var bodyPath = Theme.RoundedRect(BodyRect, 27f))
        {
            using (var bodyFill = new LinearGradientBrush(BodyRect, Color.FromArgb(0x23, 0x2C, 0x43), Color.FromArgb(0x0D, 0x12, 0x20), 58f))
            {
                g.FillPath(bodyFill, bodyPath);
            }

            var oldState = g.Save();
            g.SetClip(bodyPath, CombineMode.Intersect);

            // Reflexo diagonal no vidro/plástico.
            using (var sheen = new SolidBrush(Color.FromArgb(13, 255, 255, 255)))
            {
                g.FillPolygon(sheen, new[]
                {
                    new PointF(120f, 48f), new PointF(330f, 48f), new PointF(212f, 172f), new PointF(22f, 172f),
                });
            }

            using (var sheen2 = new SolidBrush(Color.FromArgb(8, 255, 255, 255)))
            {
                g.FillPolygon(sheen2, new[]
                {
                    new PointF(410f, 48f), new PointF(472f, 48f), new PointF(354f, 172f), new PointF(292f, 172f),
                });
            }

            if (power)
            {
                using var tint = new SolidBrush(Theme.WithAlpha(avg, (int)(16 + 18 * avgLum)));
                g.FillRectangle(tint, BodyRect);
            }

            g.Restore(oldState);
            using var bodyBorder = new Pen(Color.FromArgb(0x37, 0x44, 0x65), 1.3f);
            g.DrawPath(bodyBorder, bodyPath);
        }

        // Linha de brilho na borda superior.
        using (var topLine = new Pen(Color.FromArgb(60, 255, 255, 255), 1.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.DrawLine(topLine, BodyRect.X + 34f, BodyRect.Y + 1.8f, BodyRect.Right - 90f, BodyRect.Y + 1.8f);
        }

        // Ventoinhas.
        var rotation = power ? elapsed * (0.55 + 1.75 * avgLum) : 0.0;
        var accentBlend = power ? Theme.Mix(Color.FromArgb(0x39, 0x46, 0x67), avg, 0.32) : Color.FromArgb(0x34, 0x3E, 0x59);
        foreach (var center in FanCenters)
        {
            using (var fanFill = new SolidBrush(Color.FromArgb(0x0A, 0x0E, 0x19)))
            {
                g.FillEllipse(fanFill, center.X - 36f, center.Y - 36f, 72f, 72f);
            }

            using (var outer = new Pen(Color.FromArgb(0x36, 0x42, 0x61), 1.5f))
            {
                g.DrawEllipse(outer, center.X - 37f, center.Y - 37f, 74f, 74f);
            }

            using (var innerRing = new Pen(Theme.WithAlpha(accentBlend, power ? 120 : 60), 1.1f))
            {
                g.DrawEllipse(innerRing, center.X - 30f, center.Y - 30f, 60f, 60f);
            }

            // Pás curvas.
            for (var blade = 0; blade < 7; blade++)
            {
                var angle = rotation + blade * Math.Tau / 7.0;
                var p0 = Polar(center, 10f, angle);
                var c1 = Polar(center, 18f, angle + 0.34);
                var c2 = Polar(center, 28f, angle + 0.50);
                var p3 = Polar(center, 34f, angle + 0.30);
                using var path = new GraphicsPath();
                path.AddBezier(p0, c1, c2, p3);
                using var pen = new Pen(accentBlend, 3.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawPath(pen, path);
            }

            using (var hubFill = new SolidBrush(Color.FromArgb(0x1A, 0x22, 0x36)))
            {
                g.FillEllipse(hubFill, center.X - 13f, center.Y - 13f, 26f, 26f);
            }

            using (var hubRing = new Pen(Color.FromArgb(0x44, 0x52, 0x78), 1.3f))
            {
                g.DrawEllipse(hubRing, center.X - 13f, center.Y - 13f, 26f, 26f);
            }

            using (var hubDot = new SolidBrush(power ? Theme.WithAlpha(Theme.Mix(Color.FromArgb(0x3C, 0x48, 0x68), avg, 0.55), 220) : Color.FromArgb(0x35, 0x40, 0x5C)))
            {
                g.FillEllipse(hubDot, center.X - 4.2f, center.Y - 4.2f, 8.4f, 8.4f);
            }
        }

        // Marca no centro.
        const string brand = "iCRAFT";
        var brandSize = Theme.MeasureText(g, brand, Theme.CardTitle);
        Theme.DrawText(g, brand, Theme.CardTitle, Color.FromArgb(195, 0xB6, 0xC0, 0xDD), 448f - brandSize.Width / 2f, 99f, brandSize.Width + 2f, 20f);
        var bar = new RectangleF(448f - 15f, 122f, 30f, 2.2f);
        using (var barBrush = new LinearGradientBrush(bar, Theme.WithAlpha(Theme.AccentViolet, 180), Theme.WithAlpha(Theme.AccentCyan, 180), 0f))
        {
            Theme.FillRounded(g, bar, 1.1f, barBrush);
        }

        // Pontos de LED.
        for (var i = 0; i < Effects.LedCount; i++)
        {
            var point = LedPoints[i];
            var pixel = pixels[i];
            var maxChannel = Math.Max(pixel.R, Math.Max(pixel.G, pixel.B));
            if (power && maxChannel > 0)
            {
                var color = Theme.ToColor(pixel);
                var strength = 0.35 + 0.65 * (maxChannel / 255.0);
                DrawLedGlow(g, point, color, strength);
                using (var core = new SolidBrush(color))
                {
                    g.FillEllipse(core, point.X - 3.9f, point.Y - 3.9f, 7.8f, 7.8f);
                }

                using var highlight = new SolidBrush(Color.FromArgb((int)(70 * strength), 255, 255, 255));
                g.FillEllipse(highlight, point.X - 1.7f, point.Y - 2.1f, 2.6f, 2.2f);
            }
            else
            {
                using var off = new SolidBrush(Color.FromArgb(0x2A, 0x33, 0x49));
                g.FillEllipse(off, point.X - 3.5f, point.Y - 3.5f, 7f, 7f);
                using var offBorder = new Pen(Color.FromArgb(0x3A, 0x46, 0x62), 1f);
                g.DrawEllipse(offBorder, point.X - 3.5f, point.Y - 3.5f, 7f, 7f);
            }

            if (_settings.Mode == EffectMode.Custom)
            {
                if (i == _selectedLed)
                {
                    using var ring = new Pen(Color.White, 1.8f);
                    g.DrawEllipse(ring, point.X - 6.4f, point.Y - 6.4f, 12.8f, 12.8f);
                }
                else if (i == _hoverLed)
                {
                    using var ring = new Pen(Color.FromArgb(120, 255, 255, 255), 1.2f);
                    g.DrawEllipse(ring, point.X - 6.8f, point.Y - 6.8f, 13.6f, 13.6f);
                }
            }
        }
    }

    private static void DrawLedGlow(Graphics g, PointF point, Color color, double strength)
    {
        using (var outer = new SolidBrush(Theme.WithAlpha(color, (int)(20 * strength))))
        {
            g.FillEllipse(outer, point.X - 14f, point.Y - 14f, 28f, 28f);
        }

        using (var mid = new SolidBrush(Theme.WithAlpha(color, (int)(40 * strength))))
        {
            g.FillEllipse(mid, point.X - 9.8f, point.Y - 9.8f, 19.6f, 19.6f);
        }

        using (var inner = new SolidBrush(Theme.WithAlpha(color, (int)(72 * strength))))
        {
            g.FillEllipse(inner, point.X - 6.2f, point.Y - 6.2f, 12.4f, 12.4f);
        }
    }

    private void DrawBadges(Graphics g)
    {
        // Selo "prévia ao vivo".
        var liveRect = new RectangleF(18f, 16f, 130f, 26f);
        Theme.FillRounded(g, liveRect, 13f, Color.FromArgb(158, 0x0B, 0x0F, 0x1A));
        Theme.DrawRounded(g, liveRect, 13f, Color.FromArgb(0x26, 0x30, 0x4A), 1f);
        var liveColor = _settings.Power ? Theme.Success : Theme.TextMuted;
        using (var halo = new SolidBrush(Theme.WithAlpha(liveColor, 45)))
        {
            g.FillEllipse(halo, 26f, 23f, 12f, 12f);
        }

        using (var dot = new SolidBrush(liveColor))
        {
            g.FillEllipse(dot, 29f, 26f, 6f, 6f);
        }

        Theme.DrawText(g, Loc.T("PRÉVIA AO VIVO", "LIVE PREVIEW"), Theme.Micro, Theme.TextSecondary, 43f, 22f, 100f, 14f, StringAlignment.Near, StringAlignment.Center);

        // Selo com o nome do efeito.
        var label = _settings.Power ? EffectCatalog.Name(_settings.Mode) : Loc.T("Luz desligada", "Lights off");
        var textWidth = Theme.MeasureText(g, label, Theme.ChipFont).Width;
        var width = Math.Max(74f, textWidth + 30f);
        var pill = new RectangleF(882f - width, 16f, width, 26f);
        Theme.FillRounded(g, pill, 13f, Color.FromArgb(158, 0x0B, 0x0F, 0x1A));
        Theme.DrawRounded(g, pill, 13f, Color.FromArgb(0x26, 0x30, 0x4A), 1f);
        Theme.DrawText(g, label, Theme.ChipFont, _settings.Power ? Theme.TextPrimary : Theme.TextMuted, pill.X, pill.Y, pill.Width, pill.Height, StringAlignment.Center, StringAlignment.Center);
    }

    private static (Color Color, double Luminance) AverageColor(RgbColor[] pixels, bool power)
    {
        if (!power)
        {
            return (Color.FromArgb(0x3B, 0x48, 0x68), 0.0);
        }

        double r = 0, g = 0, b = 0;
        foreach (var p in pixels)
        {
            r += p.R;
            g += p.G;
            b += p.B;
        }

        var count = pixels.Length;
        var color = Color.FromArgb((int)Math.Round(r / count), (int)Math.Round(g / count), (int)Math.Round(b / count));
        var lum = (0.2126 * color.R + 0.7152 * color.G + 0.0722 * color.B) / 255.0;
        return (color, lum);
    }

    private static PointF Polar(PointF center, float radius, double angle)
    {
        return new PointF(center.X + (float)Math.Cos(angle) * radius, center.Y + (float)Math.Sin(angle) * radius);
    }

    private int HitTestLed(Point location)
    {
        var scale = DeviceDpi / 96f;
        var x = location.X / scale;
        var y = location.Y / scale;
        var best = -1;
        var bestDistance = 15f * 15f;
        for (var i = 0; i < LedPoints.Length; i++)
        {
            var dx = x - LedPoints[i].X;
            var dy = y - LedPoints[i].Y;
            var distance = dx * dx + dy * dy;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }

        return best;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_settings.Mode != EffectMode.Custom)
        {
            if (_hoverLed != -1)
            {
                _hoverLed = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }

            return;
        }

        var led = HitTestLed(e.Location);
        if (led != _hoverLed)
        {
            _hoverLed = led;
            Cursor = led >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverLed != -1)
        {
            _hoverLed = -1;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || _settings.Mode != EffectMode.Custom)
        {
            return;
        }

        var led = HitTestLed(e.Location);
        if (led >= 0)
        {
            _selectedLed = led;
            Invalidate();
            LedClicked?.Invoke(led);
        }
    }
}
