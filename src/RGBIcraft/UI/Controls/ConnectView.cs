using System.Drawing.Drawing2D;
using RGBIcraft.Core;

namespace RGBIcraft.UI.Controls;

/// <summary>Tela exibida enquanto o driver temporário é preparado ou se a conexão falha.</summary>
internal sealed class ConnectView : Control
{
    private const float LogicalWidth = 896f;
    private const float LogicalHeight = 660f;

    private readonly System.Windows.Forms.Timer _timer;
    private readonly PillButton _retryButton;
    private float _angle;
    private string _message = Loc.T("Preparando o driver temporário…", "Preparing the temporary driver…");
    private string _error = string.Empty;
    private bool _isError;

    public event Action? RetryRequested;

    public ConnectView()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Background;
        Size = new Size(896, 660);

        _retryButton = new PillButton
        {
            Style = PillButtonStyle.Primary,
            Icon = PillIcon.Refresh,
            BackColor = Theme.Surface,
            Location = new Point(368, 404),
            Size = new Size(160, 42),
            Visible = false,
        };
        Loc.Bind(() => _retryButton.Label = Loc.T("Tentar novamente", "Try again"));
        _retryButton.Clicked += () => RetryRequested?.Invoke();
        Controls.Add(_retryButton);

        _timer = new System.Windows.Forms.Timer { Interval = 33 };
        _timer.Tick += (_, _) =>
        {
            _angle = (_angle + 4.2f) % 360f;
            Invalidate();
        };
    }

    public void ShowConnecting(string message)
    {
        _isError = false;
        _message = message;
        _retryButton.Visible = false;
        if (IsHandleCreated && Visible)
        {
            _timer.Start();
        }

        Invalidate();
    }

    public void SetMessage(string message)
    {
        _message = message;
        Invalidate();
    }

    public void ShowError(string message)
    {
        _isError = true;
        _error = message;
        _retryButton.Visible = true;
        _timer.Stop();
        Invalidate();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible && !_isError)
        {
            _timer.Start();
        }
        else
        {
            _timer.Stop();
        }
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

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Prepare(g, DeviceDpi / 96f);
        g.Clear(BackColor);

        g.SetClip(new RectangleF(0, 0, LogicalWidth, LogicalHeight));
        Theme.DrawRadialGlow(g, new RectangleF(180f, -120f, 640f, 430f), Color.FromArgb(32, Theme.AccentViolet), Color.FromArgb(0, Theme.AccentViolet));
        Theme.DrawRadialGlow(g, new RectangleF(330f, 310f, 520f, 390f), Color.FromArgb(18, Theme.AccentCyan), Color.FromArgb(0, Theme.AccentCyan));
        g.ResetClip();

        var card = new RectangleF(148f, 92f, 600f, 424f);
        Theme.FillRounded(g, card, 24f, Color.FromArgb(0x10, 0x15, 0x22));
        Theme.DrawRounded(g, new RectangleF(card.X + 0.6f, card.Y + 0.6f, card.Width - 1.2f, card.Height - 1.2f), 24f, Theme.Border, 1.2f);

        // Símbolo com anel de progresso.
        var center = new PointF(448f, 184f);
        using (var baseRing = new Pen(Color.FromArgb(0x23, 0x2C, 0x46), 3.2f))
        {
            g.DrawEllipse(baseRing, center.X - 47f, center.Y - 47f, 94f, 94f);
        }

        if (!_isError)
        {
            using var cyanPen = new Pen(Theme.AccentCyan, 3.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(cyanPen, center.X - 47f, center.Y - 47f, 94f, 94f, _angle, 96f);
            using var violetPen = new Pen(Theme.AccentViolet, 3.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(violetPen, center.X - 47f, center.Y - 47f, 94f, 94f, _angle + 128f, 42f);
        }
        else
        {
            using var errorRing = new Pen(Color.FromArgb(110, Theme.Danger), 2.2f);
            g.DrawEllipse(errorRing, center.X - 47f, center.Y - 47f, 94f, 94f);
        }

        Icons.DrawLogo(g, new RectangleF(center.X - 29f, center.Y - 29f, 58f, 58f), 16f);

        var title = _isError ? Loc.T("Não foi possível conectar", "Could not connect") : Loc.T("Conectando à sua Arc B580", "Connecting to your Arc B580");
        Theme.DrawText(g, title, Theme.Hero, Theme.TextPrimary, 178f, 252f, 540f, 30f, StringAlignment.Center, StringAlignment.Center);

        if (_isError)
        {
            Theme.DrawText(g, _error, Theme.Body, Theme.TextSecondary, 198f, 292f, 500f, 98f, StringAlignment.Center, StringAlignment.Near, wrap: true);
            Theme.DrawText(
                g,
                Loc.T("Se persistir, consulte o log em %LOCALAPPDATA%\\RGBIcraft\\rgbicraft.log.", "If it persists, check the log at %LOCALAPPDATA%\\RGBIcraft\\rgbicraft.log."),
                Theme.Small,
                Theme.TextDim,
                178f,
                462f,
                540f,
                20f,
                StringAlignment.Center,
                StringAlignment.Center);
        }
        else
        {
            Theme.DrawText(g, _message, Theme.Body, Theme.TextSecondary, 198f, 292f, 500f, 44f, StringAlignment.Center, StringAlignment.Near, wrap: true);

            // Três pontinhos animados.
            for (var i = 0; i < 3; i++)
            {
                var phase = ((_angle / 70f) - i) % 3f;
                if (phase < 0)
                {
                    phase += 3f;
                }

                var alpha = (int)(55 + 160 * Math.Clamp(1f - phase / 2.2f, 0f, 1f));
                using var dot = new SolidBrush(Theme.WithAlpha(Theme.AccentCyan, alpha));
                g.FillEllipse(dot, 432f + i * 13f, 400f, 6f, 6f);
            }

            Theme.DrawText(g, Loc.T("Isso leva só alguns segundos.", "This only takes a few seconds."), Theme.Small, Theme.TextMuted, 198f, 428f, 500f, 20f, StringAlignment.Center, StringAlignment.Center);
        }
    }
}
