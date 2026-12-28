namespace RGBIcraft.Core;

/// <summary>Gera os quadros de 30 LEDs para cada efeito.</summary>
public static class Effects
{
    public const int LedCount = LightingSettings.LedCount;
    public const int HeaderSize = 5;
    public const int FrameSize = HeaderSize + LedCount * 3;

    private static readonly byte[] FrameHeader = [0x00, 0x53, 0x02, 0x1E, 0x00];

    /// <summary>
    /// Calcula um quadro completo. <paramref name="seconds"/> é o tempo desde o
    /// início da animação atual; o brilho global já é aplicado no resultado.
    /// </summary>
    public static RgbColor[] Render(LightingSettings settings, double seconds)
    {
        var pixels = new RgbColor[LedCount];
        if (!settings.Power)
        {
            return pixels;
        }

        var speed = Math.Clamp(settings.Speed, LightingSettings.MinSpeed, LightingSettings.MaxSpeed) / 100.0;

        switch (settings.Mode)
        {
            case EffectMode.Solid:
                Array.Fill(pixels, settings.PrimaryColor);
                break;

            case EffectMode.Gradient:
                for (var i = 0; i < LedCount; i++)
                {
                    pixels[i] = RgbColor.Lerp(settings.PrimaryColor, settings.SecondaryColor, i / (double)(LedCount - 1));
                }

                break;

            case EffectMode.Rainbow:
            {
                var offset = seconds * (0.025 + 0.26 * speed);
                for (var i = 0; i < LedCount; i++)
                {
                    pixels[i] = RgbColor.FromHsv(i / (double)LedCount + offset, 0.95, 1.0);
                }

                break;
            }

            case EffectMode.Breathing:
            {
                var omega = 0.55 + 1.95 * speed;
                var intensity = 0.10 + 0.90 * (0.5 - 0.5 * Math.Cos(omega * seconds));
                for (var i = 0; i < LedCount; i++)
                {
                    pixels[i] = settings.PrimaryColor.Scale(intensity);
                }

                break;
            }

            case EffectMode.Wave:
            {
                var omega = 0.35 + 1.65 * speed;
                for (var i = 0; i < LedCount; i++)
                {
                    var wave = 0.5 + 0.5 * Math.Sin(i / (double)LedCount * Math.Tau * 2.0 - omega * seconds);
                    pixels[i] = RgbColor.Lerp(settings.PrimaryColor, settings.SecondaryColor, wave);
                }

                break;
            }

            case EffectMode.Comet:
            {
                var loopsPerSecond = 0.035 + 0.235 * speed;
                var head = seconds * loopsPerSecond * LedCount;
                for (var i = 0; i < LedCount; i++)
                {
                    var behind = (head - i) % LedCount;
                    if (behind < 0)
                    {
                        behind += LedCount;
                    }

                    var intensity = Math.Exp(-behind / 4.6);
                    pixels[i] = settings.PrimaryColor.Scale(intensity);
                }

                break;
            }

            case EffectMode.Custom:
            {
                var custom = settings.CustomColors;
                for (var i = 0; i < LedCount; i++)
                {
                    pixels[i] = i < custom.Length ? custom[i] : RgbColor.Black;
                }

                break;
            }
        }

        var brightness = settings.Brightness / 100.0;
        if (brightness < 0.999)
        {
            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = pixels[i].Scale(brightness);
            }
        }

        return pixels;
    }

    /// <summary>Monta o pacote de 95 bytes aceito pelo MCU (ordem G, R, B).</summary>
    public static byte[] ToWireFrame(ReadOnlySpan<RgbColor> pixels)
    {
        if (pixels.Length != LedCount)
        {
            throw new ArgumentException(Loc.T($"São esperados {LedCount} LEDs.", $"{LedCount} LEDs are expected."), nameof(pixels));
        }

        var frame = new byte[FrameSize];
        FrameHeader.CopyTo(frame, 0);
        for (var i = 0; i < LedCount; i++)
        {
            var offset = HeaderSize + i * 3;
            var color = pixels[i];
            frame[offset] = color.G;
            frame[offset + 1] = color.R;
            frame[offset + 2] = color.B;
        }

        return frame;
    }

    public static RgbColor[] BlackFrame() => new RgbColor[LedCount];
}
