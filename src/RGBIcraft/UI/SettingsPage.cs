using System.Diagnostics;
using RGBIcraft.Core;
using RGBIcraft.UI.Controls;

namespace RGBIcraft.UI;

internal sealed class SettingsPage : Control
{
    private readonly LightingSettings _settings;
    private readonly ToggleSwitch _trayToggle;
    private readonly ToggleSwitch _startupToggle;
    private readonly PillButton _portugueseButton;
    private readonly PillButton _englishButton;
    private readonly PillButton _openDataButton;

    private string _signature = "—";
    private string _firmware = "—";

    public event Action? SettingsChanged;
    public event Action<AppLanguage>? LanguageSelected;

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
            Location = new Point(822, 62),
            BackColor = Theme.Surface,
        };
        _trayToggle.CheckedChanged += value =>
        {
            _settings.KeepInTray = value;
            SettingsChanged?.Invoke();
        };
        Controls.Add(_trayToggle);

        _startupToggle = new ToggleSwitch
        {
            Location = new Point(822, 121),
            BackColor = Theme.Surface,
        };
        _startupToggle.CheckedChanged += OnStartupToggleChanged;
        Controls.Add(_startupToggle);

        _portugueseButton = CreateLanguageButton("Português", 656, AppLanguage.Portuguese);
        _englishButton = CreateLanguageButton("English", 768, AppLanguage.English);

        _openDataButton = new PillButton
        {
            Style = PillButtonStyle.Secondary,
            Icon = PillIcon.Folder,
            BackColor = Theme.Surface,
            Location = new Point(698, 260),
            Size = new Size(174, 36),
        };
        _openDataButton.Clicked += OpenDataFolder;
        Controls.Add(_openDataButton);

        SyncFromSettings();
        Loc.Bind(ApplyLanguage);
    }

    private PillButton CreateLanguageButton(string label, int x, AppLanguage language)
    {
        var button = new PillButton
        {
            Label = label,
            AccessibleName = label,
            BackColor = Theme.Surface,
            Location = new Point(x, 177),
            Size = new Size(104, 34),
        };
        button.Clicked += () => LanguageSelected?.Invoke(language);
        Controls.Add(button);
        return button;
    }

    private void ApplyLanguage()
    {
        _trayToggle.AccessibleName = Loc.T("Manter na bandeja", "Keep in tray");
        _startupToggle.AccessibleName = Loc.T("Iniciar com o Windows", "Start with Windows");
        _openDataButton.Label = Loc.T("Abrir pasta de dados", "Open data folder");
        var english = Loc.Current == AppLanguage.English;
        _portugueseButton.Style = english ? PillButtonStyle.Secondary : PillButtonStyle.Primary;
        _englishButton.Style = english ? PillButtonStyle.Primary : PillButtonStyle.Secondary;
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
            Log.Warn(Loc.T($"Falha ao configurar início com o Windows: {error}", $"Failed to configure start with Windows: {error}"));
            MessageBox.Show(
                FindForm(),
                Loc.T("Não foi possível configurar o início com o Windows.\n\n", "Could not configure start with Windows.\n\n") + error,
                "RGBIcraft",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        _settings.StartWithWindows = value;
        Log.Info(Loc.T($"Início com o Windows: {(value ? "ativado" : "desativado")}", $"Start with Windows: {(value ? "enabled" : "disabled")}"));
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
            Log.Warn(Loc.T($"Não foi possível abrir a pasta de dados: {error.Message}", $"Could not open the data folder: {error.Message}"));
            MessageBox.Show(FindForm(), Loc.T("Não foi possível abrir a pasta de dados.", "Could not open the data folder."), "RGBIcraft", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
        Theme.DrawText(g, Loc.T("Comportamento", "Behavior"), Theme.CardTitle, Theme.TextPrimary, 24f, 18f, 300f, 24f);
        Theme.DrawText(g, Loc.T("Manter na bandeja", "Keep in tray"), Theme.BodyStrong, Theme.TextPrimary, 24f, 54f, 720f, 20f);
        Theme.DrawText(
            g,
            Loc.T("Ao fechar a janela, o RGBIcraft continua em segundo plano para manter os efeitos.", "When the window is closed, RGBIcraft keeps running in the background to maintain the effects."),
            Theme.Small,
            Theme.TextMuted,
            24f,
            76f,
            760f,
            18f);
        using (var divider = new Pen(Theme.BorderSoft, 1f))
        {
            g.DrawLine(divider, 24f, 105.5f, 872f, 105.5f);
            g.DrawLine(divider, 24f, 164.5f, 872f, 164.5f);
        }

        Theme.DrawText(g, Loc.T("Iniciar com o Windows", "Start with Windows"), Theme.BodyStrong, Theme.TextPrimary, 24f, 113f, 720f, 20f);
        Theme.DrawText(
            g,
            Loc.T("Abre minimizado na bandeja ao entrar no Windows e reaplica sua última iluminação.", "Opens minimized to the tray when you sign in to Windows and reapplies your last lighting."),
            Theme.Small,
            Theme.TextMuted,
            24f,
            135f,
            760f,
            18f);

        // Nos dois idiomas, para quem abriu o app no idioma errado conseguir achar.
        Theme.DrawText(g, Loc.T("Idioma (Language)", "Language (Idioma)"), Theme.BodyStrong, Theme.TextPrimary, 24f, 172f, 600f, 20f);
        Theme.DrawText(
            g,
            Loc.T("Segue o idioma do Windows até você escolher um.", "Follows the Windows language until you choose one."),
            Theme.Small,
            Theme.TextMuted,
            24f,
            194f,
            600f,
            18f);

        // Dispositivo e driver.
        Theme.DrawText(g, Loc.T("Dispositivo e driver", "Device and driver"), Theme.CardTitle, Theme.TextPrimary, 24f, 260f, 300f, 24f);
        DrawInfoRow(g, Loc.T("Placa", "Card"), "MAXSUN Intel Arc B580 iCraft · 30 LEDs", 302f);
        DrawInfoRow(g, Loc.T("Controlador", "Controller"), $"{_signature} · {_firmware}", 330f);
        DrawInfoRow(g, "Driver", "MaxSun Xe Graphic I2C 9.33.21.740 · " + Loc.T("temporário", "temporary"), 358f);
        Theme.DrawText(
            g,
            Loc.T(
                "O RGBIcraft carrega o driver oficial de ponte I²C apenas enquanto está aberto e o remove ao sair. " +
                "Nenhum serviço ou programa da Maxsun é necessário.",
                "RGBIcraft loads the official I²C bridge driver only while it is open and removes it on exit. " +
                "No Maxsun service or program is required."),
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
        var version = typeof(SettingsPage).Assembly.GetName().Version?.ToString(3);
        Theme.DrawText(g, Loc.T("Sobre o RGBIcraft", "About RGBIcraft"), Theme.CardTitle, Theme.TextPrimary, 24f, 508f, 300f, 24f);
        Theme.DrawText(
            g,
            Loc.T($"Versão {version} · Controle de iluminação para a MAXSUN Intel Arc B580 iCraft.", $"Version {version} · Lighting control for the MAXSUN Intel Arc B580 iCraft."),
            Theme.Small,
            Theme.TextSecondary,
            24f,
            538f,
            848f,
            18f);
        Theme.DrawText(
            g,
            Loc.T(
                "Projeto independente, sem vínculo com a MAXSUN ou Intel. Protocolo do controlador documentado pela comunidade; " +
                "driver de ponte © MAXSUN, assinado pela Microsoft. Créditos e licenças no arquivo LEIA-ME.",
                "Independent project, not affiliated with MAXSUN or Intel. Controller protocol documented by the community; " +
                "bridge driver © MAXSUN, signed by Microsoft. Credits and licenses in the README file."),
            Theme.Small,
            Theme.TextMuted,
            24f,
            562f,
            848f,
            40f,
            StringAlignment.Near,
            StringAlignment.Near,
            wrap: true);
        Theme.DrawText(g, Loc.T("Feito para quem só quer controlar a luz da própria placa.", "Made for people who just want to control the light on their own card."), Theme.Small, Theme.TextDim, 24f, 610f, 500f, 18f);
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
