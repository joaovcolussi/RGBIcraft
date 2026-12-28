using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RGBIcraft.Core;

public enum EffectMode
{
    Solid = 0,
    Gradient = 1,
    Rainbow = 2,
    Breathing = 3,
    Wave = 4,
    Comet = 5,
    Custom = 6,
}

/// <summary>Cor RGB de 8 bits por canal.</summary>
[JsonConverter(typeof(RgbColorJsonConverter))]
public readonly record struct RgbColor(byte R, byte G, byte B)
{
    public static readonly RgbColor Black = new(0, 0, 0);
    public static readonly RgbColor White = new(255, 255, 255);

    public static RgbColor FromHex(string? hex)
    {
        return TryParseHex(hex, out var color) ? color : Black;
    }

    public static bool TryParseHex(string? value, out RgbColor color)
    {
        color = Black;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var s = value.Trim();
        if (s.StartsWith('#'))
        {
            s = s[1..];
        }

        if (s.Length != 6 || !s.All(Uri.IsHexDigit))
        {
            return false;
        }

        var r = byte.Parse(s.AsSpan(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var g = byte.Parse(s.AsSpan(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var b = byte.Parse(s.AsSpan(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        color = new RgbColor(r, g, b);
        return true;
    }

    public string ToHex() => $"#{R:X2}{G:X2}{B:X2}";

    public RgbColor Scale(double factor)
    {
        factor = Math.Clamp(factor, 0.0, 1.0);
        return new RgbColor(
            (byte)Math.Round(R * factor),
            (byte)Math.Round(G * factor),
            (byte)Math.Round(B * factor));
    }

    public static RgbColor Lerp(RgbColor a, RgbColor b, double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return new RgbColor(
            (byte)Math.Round(a.R + (b.R - a.R) * t),
            (byte)Math.Round(a.G + (b.G - a.G) * t),
            (byte)Math.Round(a.B + (b.B - a.B) * t));
    }

    /// <summary>Converte HSV (h, s, v entre 0 e 1) para RGB.</summary>
    public static RgbColor FromHsv(double h, double s, double v)
    {
        h -= Math.Floor(h);
        s = Math.Clamp(s, 0.0, 1.0);
        v = Math.Clamp(v, 0.0, 1.0);

        var h6 = h * 6.0;
        var sector = (int)Math.Floor(h6);
        var f = h6 - sector;
        var p = v * (1.0 - s);
        var q = v * (1.0 - s * f);
        var t = v * (1.0 - s * (1.0 - f));

        var (r, g, b) = (sector % 6) switch
        {
            0 => (v, t, p),
            1 => (q, v, p),
            2 => (p, v, t),
            3 => (p, q, v),
            4 => (t, p, v),
            _ => (v, p, q),
        };

        return new RgbColor(
            (byte)Math.Round(r * 255.0),
            (byte)Math.Round(g * 255.0),
            (byte)Math.Round(b * 255.0));
    }
}

public sealed class RgbColorJsonConverter : JsonConverter<RgbColor>
{
    public override RgbColor Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String && RgbColor.TryParseHex(reader.GetString(), out var color))
        {
            return color;
        }

        throw new JsonException(Loc.T("Cor inválida; esperado algo como \"#7C5CFF\".", "Invalid color; expected something like \"#7C5CFF\"."));
    }

    public override void Write(Utf8JsonWriter writer, RgbColor value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToHex());
    }
}

/// <summary>Estado completo da iluminação e preferências do app.</summary>
public sealed class LightingSettings
{
    public const int LedCount = 30;
    public const int MinSpeed = 1;
    public const int MaxSpeed = 100;

    public EffectMode Mode { get; set; } = EffectMode.Solid;
    public RgbColor PrimaryColor { get; set; } = new(0xFF, 0x00, 0x00);
    public RgbColor SecondaryColor { get; set; } = new(0x22, 0xD3, 0xEE);
    public RgbColor[] CustomColors { get; set; } = CreateDefaultCustomColors();
    public int Brightness { get; set; } = 100;
    public int Speed { get; set; } = 50;
    public bool Power { get; set; } = true;
    public bool KeepInTray { get; set; } = true;
    public bool StartWithWindows { get; set; } = true;

    /// <summary>Idioma escolhido, ou null para seguir o do Windows.</summary>
    public AppLanguage? Language { get; set; }

    [JsonIgnore]
    public bool IsAnimated => Mode is EffectMode.Rainbow or EffectMode.Breathing or EffectMode.Wave or EffectMode.Comet;

    public static RgbColor[] CreateDefaultCustomColors()
    {
        var colors = new RgbColor[LedCount];
        for (var i = 0; i < colors.Length; i++)
        {
            colors[i] = RgbColor.FromHsv(i / (double)colors.Length, 0.82, 1.0);
        }

        return colors;
    }

    public LightingSettings Clone()
    {
        return new LightingSettings
        {
            Mode = Mode,
            PrimaryColor = PrimaryColor,
            SecondaryColor = SecondaryColor,
            CustomColors = (RgbColor[])CustomColors.Clone(),
            Brightness = Brightness,
            Speed = Speed,
            Power = Power,
            KeepInTray = KeepInTray,
            StartWithWindows = StartWithWindows,
            Language = Language,
        };
    }

    public void Normalize()
    {
        if (!Enum.IsDefined(Mode))
        {
            Mode = EffectMode.Gradient;
        }

        if (Language is { } language && !Enum.IsDefined(language))
        {
            Language = null;
        }

        Brightness = Math.Clamp(Brightness, 0, 100);
        Speed = Math.Clamp(Speed, MinSpeed, MaxSpeed);

        if (CustomColors is null || CustomColors.Length != LedCount)
        {
            var fixedColors = CreateDefaultCustomColors();
            if (CustomColors is not null)
            {
                Array.Copy(CustomColors, fixedColors, Math.Min(CustomColors.Length, fixedColors.Length));
            }

            CustomColors = fixedColors;
        }
    }
}

public static class EffectCatalog
{
    public static readonly EffectMode[] All =
    [
        EffectMode.Solid,
        EffectMode.Gradient,
        EffectMode.Rainbow,
        EffectMode.Breathing,
        EffectMode.Wave,
        EffectMode.Comet,
        EffectMode.Custom,
    ];

    public static string Name(EffectMode mode) => mode switch
    {
        EffectMode.Solid => Loc.T("Sólida", "Solid"),
        EffectMode.Gradient => Loc.T("Gradiente", "Gradient"),
        EffectMode.Rainbow => Loc.T("Arco-íris", "Rainbow"),
        EffectMode.Breathing => Loc.T("Respiração", "Breathing"),
        EffectMode.Wave => Loc.T("Onda", "Wave"),
        EffectMode.Comet => Loc.T("Cometa", "Comet"),
        EffectMode.Custom => Loc.T("Personalizado", "Custom"),
        _ => Loc.T("Efeito", "Effect"),
    };

    public static string Description(EffectMode mode) => mode switch
    {
        EffectMode.Solid => Loc.T("Uma única cor em todos os LEDs.", "A single color on every LED."),
        EffectMode.Gradient => Loc.T("Transição suave entre duas cores.", "A smooth blend between two colors."),
        EffectMode.Rainbow => Loc.T("Cores do arco-íris girando pela placa.", "Rainbow colors rotating around the card."),
        EffectMode.Breathing => Loc.T("A cor escolhida pulsa suavemente.", "The chosen color pulses gently."),
        EffectMode.Wave => Loc.T("Duas cores se misturam em ondas.", "Two colors blend in waves."),
        EffectMode.Comet => Loc.T("Um ponto de luz com cauda atravessa a placa.", "A point of light with a tail crosses the card."),
        EffectMode.Custom => Loc.T("Escolha a cor de cada um dos 30 LEDs.", "Choose the color of each of the 30 LEDs."),
        _ => string.Empty,
    };

    public static bool NeedsSecondColor(EffectMode mode) => mode is EffectMode.Gradient or EffectMode.Wave;

    public static bool IsAnimated(EffectMode mode) => mode is EffectMode.Rainbow or EffectMode.Breathing or EffectMode.Wave or EffectMode.Comet;
}
