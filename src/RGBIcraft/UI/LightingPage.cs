using System.Drawing.Drawing2D;
using RGBIcraft.Core;
using RGBIcraft.UI.Controls;

namespace RGBIcraft.UI;

internal sealed class LightingPage : Control
{
    private const float PageWidth = 896f;
    private const float PageHeight = 660f;

    private readonly LightingSettings _settings;
    private readonly PreviewPanel _preview;
    private readonly EffectChip[] _chips;
    private readonly ColorTiles _tiles;
    private readonly ColorPalette _palette;
    private readonly HexInput _hexNormal;
    private readonly PillButton _chooseNormal;
    private readonly CustomLedGrid _ledGrid;
    private readonly ColorPalette _customPalette;
    private readonly HexInput _hexCustom;
    private readonly PillButton _chooseCustom;
    private readonly PillButton _fillAllButton;
    private readonly PillButton _rainbowFillButton;
    private readonly ModernSlider _brightnessSlider;
    private readonly ModernSlider _speedSlider;

    private int _selectedSlot;
    private int _selectedLed;
    private EngineStatus _status = EngineStatus.Ok;
    private bool _suppress;

    public event Action? SettingsChanged;

    public LightingPage(LightingSettings settings)
    {
        _settings = settings;
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Background;
        Size = new Size(896, 660);

        _preview = new PreviewPanel(settings)
        {
            Location = new Point(0, 0),
        };
        _preview.LedClicked += index => SelectLed(index);
        Controls.Add(_preview);

        _chips = new EffectChip[EffectCatalog.All.Length];
        for (var i = 0; i < EffectCatalog.All.Length; i++)
        {
            var chip = new EffectChip(EffectCatalog.All[i])
            {
                Location = new Point(i * 129, 238),
            };
            chip.Clicked += OnChipClicked;
            _chips[i] = chip;
            Controls.Add(chip);
        }

        _tiles = new ColorTiles
        {
            Location = new Point(22, 352),
        };
        _tiles.SlotSelected += slot =>
        {
            _selectedSlot = slot;
            SyncColorSelection();
        };
        Controls.Add(_tiles);

        _palette = new ColorPalette(12)
        {
            Location = new Point(22, 450),
        };
        _palette.ColorPicked += OnPalettePicked;
        Controls.Add(_palette);

        _hexNormal = new HexInput
        {
            Location = new Point(338, 352),
        };
        _hexNormal.ColorChanged += OnHexChanged;
        Controls.Add(_hexNormal);

        _chooseNormal = new PillButton
        {
            Style = PillButtonStyle.Secondary,
            BackColor = Theme.Surface,
            Location = new Point(442, 352),
            Size = new Size(88, 36),
        };
        _chooseNormal.Clicked += () => OpenColorDialog(false);
        Controls.Add(_chooseNormal);

        _ledGrid = new CustomLedGrid
        {
            Location = new Point(22, 368),
        };
        _ledGrid.SelectedIndexChanged += SelectLed;
        Controls.Add(_ledGrid);

        _customPalette = new ColorPalette(6)
        {
            Location = new Point(318, 398),
        };
        _customPalette.ColorPicked += OnPalettePicked;
        Controls.Add(_customPalette);

        _hexCustom = new HexInput
        {
            Location = new Point(322, 480),
        };
        _hexCustom.ColorChanged += OnHexChanged;
        Controls.Add(_hexCustom);

        _chooseCustom = new PillButton
        {
            Style = PillButtonStyle.Secondary,
            BackColor = Theme.Surface,
            Location = new Point(426, 480),
            Size = new Size(98, 36),
        };
        _chooseCustom.Clicked += () => OpenColorDialog(true);
        Controls.Add(_chooseCustom);

        _fillAllButton = new PillButton
        {
            Style = PillButtonStyle.Ghost,
            BackColor = Theme.Surface,
            Location = new Point(22, 460),
            Size = new Size(132, 36),
        };
        _fillAllButton.Clicked += FillAllLeds;
        Controls.Add(_fillAllButton);

        _rainbowFillButton = new PillButton
        {
            Style = PillButtonStyle.Ghost,
            BackColor = Theme.Surface,
            Location = new Point(162, 460),
            Size = new Size(136, 36),
        };
        _rainbowFillButton.Clicked += FillRainbowLeds;
        Controls.Add(_rainbowFillButton);

        _brightnessSlider = new ModernSlider
        {
            Location = new Point(582, 376),
        };
        _brightnessSlider.ValueChanged += value =>
        {
            if (_suppress)
            {
                return;
            }

            _settings.Brightness = value;
            NotifySettingsChanged();
        };
        Controls.Add(_brightnessSlider);

        _speedSlider = new ModernSlider
        {
            Location = new Point(582, 456),
        };
        _speedSlider.ValueChanged += value =>
        {
            if (_suppress)
            {
                return;
            }

            _settings.Speed = value;
            NotifySettingsChanged();
        };
        Controls.Add(_speedSlider);

        Loc.Bind(() =>
        {
            _chooseNormal.Label = _chooseCustom.Label = Loc.T("Escolher…", "Choose…");
            _fillAllButton.Label = Loc.T("Preencher tudo", "Fill all");
            _rainbowFillButton.Label = Loc.T("Arco-íris", "Rainbow");
            SyncAll();
        });
    }

    public void SetEngineStatus(EngineStatus status)
    {
        if (_status != status)
        {
            _status = status;
            Invalidate();
        }
    }

    public void RefreshFromSettings()
    {
        SyncAll();
    }

    public void SetPreviewActive(bool active)
    {
        _preview.SetPreviewActive(active);
    }

    private void OnChipClicked(EffectMode mode)
    {
        if (_settings.Mode == mode)
        {
            return;
        }

        _settings.Mode = mode;
        if (mode == EffectMode.Custom)
        {
            _selectedLed = Math.Clamp(_selectedLed, 0, Effects.LedCount - 1);
        }

        _selectedSlot = 0;
        SyncAll();
        NotifySettingsChanged();
    }

    private RgbColor CurrentNormalColor =>
        _settings.Mode == EffectMode.Custom
            ? _settings.CustomColors[_selectedLed]
            : _selectedSlot == 0 ? _settings.PrimaryColor : _settings.SecondaryColor;

    private void SetCurrentNormalColor(RgbColor color)
    {
        if (_settings.Mode == EffectMode.Custom)
        {
            var colors = (RgbColor[])_settings.CustomColors.Clone();
            colors[_selectedLed] = color;
            _settings.CustomColors = colors;
            return;
        }

        if (_selectedSlot == 0)
        {
            _settings.PrimaryColor = color;
        }
        else
        {
            _settings.SecondaryColor = color;
        }
    }

    private void OnPalettePicked(RgbColor color)
    {
        if (_suppress)
        {
            return;
        }

        ApplyColor(color, fromHex: false);
    }

    private void OnHexChanged(RgbColor color)
    {
        if (_suppress)
        {
            return;
        }

        ApplyColor(color, fromHex: true);
    }

    private void ApplyColor(RgbColor color, bool fromHex)
    {
        if (_settings.Mode == EffectMode.Custom)
        {
            var colors = (RgbColor[])_settings.CustomColors.Clone();
            colors[_selectedLed] = color;
            _settings.CustomColors = colors;
            SyncCustomSelection(fromHex);
        }
        else
        {
            SetCurrentNormalColor(color);
            SyncColorSelection(fromHex);
        }

        NotifySettingsChanged();
    }

    private void OpenColorDialog(bool customMode)
    {
        var current = customMode ? _settings.CustomColors[_selectedLed] : CurrentNormalColor;
        using var dialog = new ColorDialog
        {
            FullOpen = true,
            AnyColor = true,
            Color = Theme.ToColor(current),
            AllowFullOpen = true,
        };

        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            ApplyColor(Theme.ToRgb(dialog.Color), fromHex: false);
        }
    }

    private void SelectLed(int index)
    {
        _selectedLed = Math.Clamp(index, 0, Effects.LedCount - 1);
        _preview.SelectedLed = _selectedLed;
        _ledGrid.SetSelectedIndexSilent(_selectedLed);
        if (_settings.Mode == EffectMode.Custom)
        {
            SyncCustomSelection(fromHex: false);
            Invalidate();
        }
    }

    private void FillAllLeds()
    {
        var color = _settings.CustomColors[_selectedLed];
        var colors = new RgbColor[Effects.LedCount];
        Array.Fill(colors, color);
        _settings.CustomColors = colors;
        SyncCustomSelection(fromHex: false);
        NotifySettingsChanged();
    }

    private void FillRainbowLeds()
    {
        _settings.CustomColors = LightingSettings.CreateDefaultCustomColors();
        SyncCustomSelection(fromHex: false);
        NotifySettingsChanged();
    }

    private void SyncAll()
    {
        _suppress = true;
        try
        {
            var custom = _settings.Mode == EffectMode.Custom;
            var showSecond = EffectCatalog.NeedsSecondColor(_settings.Mode);
            if (!showSecond)
            {
                _selectedSlot = 0;
            }

            foreach (var chip in _chips)
            {
                chip.Selected = chip.Mode == _settings.Mode;
            }

            _tiles.Visible = !custom;
            _palette.Visible = !custom;
            _hexNormal.Visible = !custom;
            _chooseNormal.Visible = !custom;

            _ledGrid.Visible = custom;
            _customPalette.Visible = custom;
            _hexCustom.Visible = custom;
            _chooseCustom.Visible = custom;
            _fillAllButton.Visible = custom;
            _rainbowFillButton.Visible = custom;

            _brightnessSlider.SetValueSilent(_settings.Brightness);
            _speedSlider.SetValueSilent(_settings.Speed);
            _speedSlider.Enabled = EffectCatalog.IsAnimated(_settings.Mode);

            if (custom)
            {
                _ledGrid.SetColors(_settings.CustomColors);
                _ledGrid.SetSelectedIndexSilent(_selectedLed);
                _preview.SelectedLed = _selectedLed;
                SyncCustomSelection(fromHex: false);
            }
            else
            {
                var (firstLabel, secondLabel) = _settings.Mode switch
                {
                    EffectMode.Gradient => (Loc.T("Cor inicial", "Start color"), Loc.T("Cor final", "End color")),
                    EffectMode.Wave => (Loc.T("Onda A", "Wave A"), Loc.T("Onda B", "Wave B")),
                    _ => (Loc.T("Cor principal", "Main color"), ""),
                };
                _tiles.Configure(firstLabel, secondLabel, showSecond);
                SyncColorSelection();
            }

            _preview.UpdateSettings();
        }
        finally
        {
            _suppress = false;
        }

        Invalidate();
    }

    private void SyncColorSelection(bool fromHex = false)
    {
        _tiles.SetColors(_settings.PrimaryColor, _settings.SecondaryColor, _selectedSlot);
        var current = CurrentNormalColor;
        _palette.SetActiveColor(current);
        if (!fromHex || !_hexNormal.ContainsFocus)
        {
            _hexNormal.SetColor(current);
        }

        _preview.UpdateSettings();
        Invalidate();
    }

    private void SyncCustomSelection(bool fromHex)
    {
        var colors = _settings.CustomColors;
        var current = colors[Math.Clamp(_selectedLed, 0, colors.Length - 1)];
        _ledGrid.SetColors(colors);
        _ledGrid.SetSelectedIndexSilent(_selectedLed);
        _preview.SelectedLed = _selectedLed;
        _customPalette.SetActiveColor(current);
        if (!fromHex)
        {
            _hexCustom.SetColor(current);
        }

        _preview.UpdateSettings();
        Invalidate();
    }

    private void NotifySettingsChanged()
    {
        if (_suppress)
        {
            return;
        }

        _preview.UpdateSettings();
        Invalidate();
        SettingsChanged?.Invoke();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Prepare(g, DeviceDpi / 96f);
        g.Clear(BackColor);

        var custom = _settings.Mode == EffectMode.Custom;

        // Seção de efeitos.
        Theme.DrawText(g, Loc.T("EFEITO", "EFFECT"), Theme.Micro, Theme.TextDim, 2f, 214f, 100f, 16f, StringAlignment.Near, StringAlignment.Center);
        Theme.DrawText(
            g,
            EffectCatalog.Description(_settings.Mode),
            Theme.Small,
            Theme.TextMuted,
            250f,
            213f,
            646f,
            18f,
            StringAlignment.Far,
            StringAlignment.Center);

        // Cartão de cores.
        var leftCard = new RectangleF(0.5f, 310.5f, 551f, 271f);
        Theme.FillRounded(g, leftCard, 18f, Theme.Surface);
        Theme.DrawRounded(g, leftCard, 18f, Theme.Border, 1.2f);

        if (custom)
        {
            Theme.DrawText(g, Loc.T("Cores por LED", "Colors per LED"), Theme.CardTitle, Theme.TextPrimary, 22f, 322f, 240f, 22f);
            Theme.DrawText(g, Loc.T("Selecione um LED e escolha a cor.", "Select an LED and choose its color."), Theme.Small, Theme.TextMuted, 22f, 345f, 260f, 18f);
            Theme.DrawText(g, Loc.T("Clique também nos LEDs da prévia.", "You can also click the preview LEDs."), Theme.Small, Theme.TextMuted, 22f, 512f, 280f, 18f);

            using var divider = new Pen(Theme.BorderSoft, 1f);
            g.DrawLine(divider, 305.5f, 334f, 305.5f, 558f);

            Theme.DrawText(g, Loc.T("LED SELECIONADO", "SELECTED LED"), Theme.Micro, Theme.TextDim, 322f, 323f, 150f, 14f);
            Theme.DrawText(g, $"LED {_selectedLed + 1:00}", Theme.H2, Theme.TextPrimary, 322f, 340f, 130f, 26f);
            Theme.DrawText(g, Loc.T("CORES RÁPIDAS", "QUICK COLORS"), Theme.Micro, Theme.TextDim, 322f, 383f, 216f, 14f);
            Theme.DrawText(g, Loc.T("A cor é aplicada só neste LED.", "The color applies to this LED only."), Theme.Small, Theme.TextMuted, 322f, 526f, 216f, 18f);

            var swatchColor = Theme.ToColor(_settings.CustomColors[_selectedLed]);
            var swatchRect = new RectangleF(482f, 329f, 46f, 46f);
            using (var shadow = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
            {
                Theme.FillRounded(g, new RectangleF(swatchRect.X, swatchRect.Y + 2f, swatchRect.Width, swatchRect.Height), 13f, shadow);
            }

            Theme.FillRounded(g, swatchRect, 13f, swatchColor);
            Theme.DrawRounded(g, swatchRect, 13f, Color.FromArgb(90, 255, 255, 255), 1.2f);
        }
        else
        {
            Theme.DrawText(g, Loc.T("Cores", "Colors"), Theme.CardTitle, Theme.TextPrimary, 22f, 322f, 240f, 22f);
            Theme.DrawText(g, Loc.T("CORES RÁPIDAS", "QUICK COLORS"), Theme.Micro, Theme.TextDim, 22f, 432f, 180f, 14f);
            Theme.DrawText(g, Loc.T("Clique em uma cor ou digite o hexadecimal", "Click a color or type the hex code"), Theme.Small, Theme.TextMuted, 252f, 430f, 278f, 18f, StringAlignment.Far, StringAlignment.Center);
            Theme.DrawText(g, Loc.T("PRÉVIA DO EFEITO", "EFFECT PREVIEW"), Theme.Micro, Theme.TextDim, 22f, 505f, 220f, 14f);

            // Faixa de prévia do efeito.
            var strip = new RectangleF(22f, 526f, 508f, 12f);
            using (var stripPath = Theme.RoundedRect(strip, 6f))
            {
                var oldClip = g.Save();
                g.SetClip(stripPath, CombineMode.Intersect);
                using (var stripBase = new SolidBrush(Color.FromArgb(0x18, 0x1F, 0x31)))
                {
                    g.FillRectangle(stripBase, strip);
                }

                if (_settings.Power)
                {
                    var pixels = Effects.Render(_settings, 0.0);
                    var slice = strip.Width / pixels.Length;
                    for (var i = 0; i < pixels.Length; i++)
                    {
                        using var brush = new SolidBrush(Theme.ToColor(pixels[i]));
                        g.FillRectangle(brush, strip.X + i * slice, strip.Y, slice + 0.6f, strip.Height);
                    }
                }

                g.Restore(oldClip);
            }

            Theme.DrawRounded(g, strip, 6f, Color.FromArgb(0x35, 0x40, 0x5C), 1f);
        }

        // Cartão de brilho e velocidade.
        var rightCard = new RectangleF(568.5f, 310.5f, 327f, 271f);
        Theme.FillRounded(g, rightCard, 18f, Theme.Surface);
        Theme.DrawRounded(g, rightCard, 18f, Theme.Border, 1.2f);
        Theme.DrawText(g, Loc.T("Brilho e ritmo", "Brightness and pace"), Theme.CardTitle, Theme.TextPrimary, 590f, 322f, 260f, 22f);

        Theme.DrawText(g, Loc.T("Brilho", "Brightness"), Theme.BodyStrong, Theme.TextSecondary, 590f, 350f, 160f, 20f);
        Theme.DrawText(g, $"{_settings.Brightness}%", Theme.Value, Theme.TextPrimary, 774f, 348f, 100f, 22f, StringAlignment.Far, StringAlignment.Center);

        var animated = EffectCatalog.IsAnimated(_settings.Mode);
        Theme.DrawText(g, Loc.T("Velocidade", "Speed"), Theme.BodyStrong, animated ? Theme.TextSecondary : Theme.TextMuted, 590f, 429f, 160f, 20f);
        Theme.DrawText(
            g,
            animated ? $"{_settings.Speed}%" : Loc.T("Estático", "Static"),
            animated ? Theme.Value : Theme.SmallStrong,
            animated ? Theme.TextPrimary : Theme.TextMuted,
            744f,
            animated ? 427f : 430f,
            130f,
            22f,
            StringAlignment.Far,
            StringAlignment.Center);

        using (var divider = new Pen(Theme.BorderSoft, 1f))
        {
            g.DrawLine(divider, 590f, 508.5f, 874f, 508.5f);
        }

        Icons.DrawInfo(g, new RectangleF(590f, 522f, 16f, 16f), Theme.TextMuted);
        var note = !_settings.Power
            ? Loc.T("Luzes desligadas. Ative no botão acima para aplicar o efeito.", "Lights are off. Use the switch above to apply the effect.")
            : animated
                ? Loc.T("O efeito continua rodando com o app aberto ou minimizado na bandeja.", "The effect keeps running while the app is open or minimized to the tray.")
                : Loc.T("Efeito estático: a placa mantém a cor sem precisar de atualizações contínuas.", "Static effect: the card keeps the color without continuous updates.");
        Theme.DrawText(g, note, Theme.Small, Theme.TextMuted, 613f, 519f, 261f, 50f, StringAlignment.Near, StringAlignment.Near, wrap: true);

        // Rodapé de status.
        Color statusColor;
        string statusText;
        switch (_status)
        {
            case EngineStatus.Fault:
                statusColor = Theme.Danger;
                statusText = Loc.T("Falha na comunicação — tentando reconectar…", "Communication failure — trying to reconnect…");
                break;
            case EngineStatus.Retrying:
                statusColor = Theme.Warning;
                statusText = Loc.T("Reconectando à placa…", "Reconnecting to the card…");
                break;
            default:
                statusColor = _settings.Power ? Theme.Success : Theme.TextMuted;
                statusText = _settings.Power ? Loc.T("Alterações aplicadas em tempo real", "Changes applied in real time") : Loc.T("Luz desligada — efeito pausado", "Lights off — effect paused");
                break;
        }

        using (var halo = new SolidBrush(Theme.WithAlpha(statusColor, 42)))
        {
            g.FillEllipse(halo, 1f, 607f, 14f, 14f);
        }

        using (var dot = new SolidBrush(statusColor))
        {
            g.FillEllipse(dot, 4.4f, 610.4f, 7.2f, 7.2f);
        }

        Theme.DrawText(g, statusText, Theme.Small, _status == EngineStatus.Ok ? Theme.TextSecondary : statusColor, 22f, 604f, 440f, 20f, StringAlignment.Near, StringAlignment.Center);

        var footerNote = Loc.T("Driver temporário ativo · removido ao encerrar", "Temporary driver active · removed on exit");
        var footerWidth = Theme.MeasureText(g, footerNote, Theme.Small).Width;
        var footerX = 896f - footerWidth - 18f;
        Icons.DrawLock(g, new RectangleF(footerX - 19f, 606f, 15f, 15f), Theme.TextDim);
        Theme.DrawText(g, footerNote, Theme.Small, Theme.TextDim, footerX, 604f, footerWidth + 2f, 20f, StringAlignment.Near, StringAlignment.Center);
    }
}
