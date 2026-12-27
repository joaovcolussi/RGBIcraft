using System.Diagnostics;
using RGBIcraft.Core;
using RGBIcraft.UI.Controls;

namespace RGBIcraft.UI;

internal sealed class SettingsPage : Control
{
    private readonly LightingSettings _settings;
    private readonly ToggleSwitch _trayToggle;
    private readonly ToggleSwitch _startupToggle;
    private readonly PillButton _openDataButton;

    private string _signature = "—";
    private string _firmware = "—";

    public event Action? SettingsChanged;

    public SettingsPage(LightingSettings settings)
    {
        _settings = settings;
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Background;
        Size = new Size(896, 660);

        _trayToggle = new ToggleSwitch
        {
            Location = new Point(822, 70),
            BackColor = Theme.Surface,
            AccessibleName = "Manter na bandeja",
        };
        _trayToggle.CheckedChanged += value =>
        {
            _settings.KeepInTray = value;
            SettingsChanged?.Invoke();
        };
        Controls.Add(_trayToggle);

        _startupToggle = new ToggleSwitch
        {
            Location = new Point(822, 154),
            BackColor = Theme.Surface,
            AccessibleName = "Iniciar com o Windows",
        };
        _startupToggle.CheckedChanged += OnStartupToggleChanged;
        Controls.Add(_startupToggle);

        _openDataButton = new PillButton
        {
            Label = "Abrir pasta de dados",
            Style = PillButtonStyle.Secondary,
            Icon = PillIcon.Folder,
            BackColor = Theme.Surface,
            Location = new Point(698, 260),
            Size = new Size(174, 36),
        };
        _openDataButton.Clicked += OpenDataFolder;
        Controls.Add(_openDataButton);

        SyncFromSettings();
    }

    public void SetDeviceInfo(string signature, string firmware)
    {
        _signature = string.IsNullOrWhiteSpace(signature) ? "—" : signature;
        _firmware = string.IsNullOrWhiteSpace(firmware) ? "—" : firmware;
        Invalidate();
    }

    public void SyncFromSettings()
    {
        _trayToggle.SetChecked(_settings.KeepInTray);
        _startupToggle.SetChecked(_settings.StartWithWindows);
        Invalidate();
    }

    private void OnStartupToggleChanged(bool value)
    {
        if (!StartupManager.SetEnabled(value, out var error))
        {
            _startupToggle.SetChecked(!value);
            Log.Warn($"Falha ao configurar início com o Windows: {error}");
            MessageBox.Show(
                FindForm(),
                "Não foi possível configurar o início com o Windows.\n\n" + error,
                "RGBIcraft",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        _settings.StartWithWindows = value;
        Log.Info($"Início com o Windows: {(value ? "ativado" : "desativado")}");
        SettingsChanged?.Invoke();
    }

    private void OpenDataFolder()
    {
        try
        {
            Directory.CreateDirectory(Log.DirectoryPath);
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{Log.DirectoryPath}\"",
                UseShellExecute = true,
            });
        }
        catch (Exception error)
        {
            Log.Warn($"Não foi possível abrir a pasta de dados: {error.Message}");
            MessageBox.Show(FindForm(), "Não foi possível abrir a pasta de dados.", "RGBIcraft", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Prepare(g, DeviceDpi / 96f);
        g.Clear(BackColor);

        DrawCard(g, new RectangleF(0.5f, 0.5f, 895f, 226f));
        DrawCard(g, new RectangleF(0.5f, 242.5f, 895f, 232f));
        DrawCard(g, new RectangleF(0.5f, 490.5f, 895f, 154f));

        // Comportamento.
        Theme.DrawText(g, "Comportamento", Theme.CardTitle, Theme.TextPrimary, 24f, 18f, 300f, 24f);
        Theme.DrawText(g, "Manter na bandeja", Theme.BodyStrong, Theme.TextPrimary, 24f, 60f, 720f, 20f);
        Theme.DrawText(
            g,
            "Ao fechar a janela, o RGBIcraft continua em segundo plano para manter os efeitos.",
            Theme.Small,
            Theme.TextMuted,
            24f,
            82f,
            760f,
            18f);
        using (var divider = new Pen(Theme.BorderSoft, 1f))
        {
            g.DrawLine(divider, 24f, 126.5f, 872f, 126.5f);
        }

        Theme.DrawText(g, "Iniciar com o Windows", Theme.BodyStrong, Theme.TextPrimary, 24f, 144f, 720f, 20f);
        Theme.DrawText(
            g,
            "Abre minimizado na bandeja ao entrar no Windows e reaplica sua última iluminação.",
            Theme.Small,
            Theme.TextMuted,
            24f,
            166f,
            760f,
            18f);

        // Dispositivo e driver.
        Theme.DrawText(g, "Dispositivo e driver", Theme.CardTitle, Theme.TextPrimary, 24f, 260f, 300f, 24f);
        DrawInfoRow(g, "Placa", "MAXSUN Intel Arc B580 iCraft · 30 LEDs", 302f);
        DrawInfoRow(g, "Controlador", $"{_signature} · {_firmware}", 330f);
        DrawInfoRow(g, "Driver", "MaxSun Xe Graphic I2C 9.33.21.740 · temporário", 358f);
        Theme.DrawText(
            g,
            "O RGBIcraft carrega o driver oficial de ponte I²C apenas enquanto está aberto e o remove ao sair. " +
            "Nenhum serviço ou programa da Maxsun é necessário.",
            Theme.Small,
            Theme.TextMuted,
            24f,
            394f,
            848f,
            42f,
            StringAlignment.Near,
            StringAlignment.Near,
            wrap: true);

        // Sobre.
        Theme.DrawText(g, "Sobre o RGBIcraft", Theme.CardTitle, Theme.TextPrimary, 24f, 508f, 300f, 24f);
        Theme.DrawText(
            g,
            $"Versão {typeof(SettingsPage).Assembly.GetName().Version?.ToString(3)} · Controle de iluminação para a MAXSUN Intel Arc B580 iCraft.",
            Theme.Small,
            Theme.TextSecondary,
            24f,
            538f,
            848f,
            18f);
        Theme.DrawText(
            g,
            "Projeto independente, sem vínculo com a MAXSUN ou Intel. Protocolo do controlador documentado pela comunidade; " +
            "driver de ponte © MAXSUN, assinado pela Microsoft. Créditos e licenças no arquivo LEIA-ME.",
            Theme.Small,
            Theme.TextMuted,
            24f,
            562f,
            848f,
            40f,
            StringAlignment.Near,
            StringAlignment.Near,
            wrap: true);
        Theme.DrawText(g, "Feito para quem só quer controlar a luz da própria placa.", Theme.Small, Theme.TextDim, 24f, 610f, 500f, 18f);
    }

    private static void DrawCard(Graphics g, RectangleF rect)
    {
        Theme.FillRounded(g, rect, 18f, Theme.Surface);
        Theme.DrawRounded(g, rect, 18f, Theme.Border, 1.2f);
    }

    private static void DrawInfoRow(Graphics g, string label, string value, float y)
    {
        Theme.DrawText(g, label, Theme.Small, Theme.TextMuted, 24f, y, 140f, 18f);
        Theme.DrawText(g, value, Theme.Body, Theme.TextPrimary, 160f, y - 1f, 520f, 20f, ellipsis: true);
    }
}
