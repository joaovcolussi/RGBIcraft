using System.Diagnostics;

namespace RGBIcraft.Core;

public enum EngineStatus
{
    Ok,
    Retrying,
    Fault,
}

/// <summary>
/// Intervalos de reenvio do quadro atual. Logo após ligar (ou voltar da
/// suspensão) o MCU pode aceitar um quadro pelo I²C sem aplicá-lo, e nada na
/// resposta indica isso; por isso o mesmo quadro é repetido por um tempo.
/// </summary>
public sealed record EngineTiming(TimeSpan SettleWindow, TimeSpan SettleInterval, TimeSpan KeepAliveInterval)
{
    public static readonly EngineTiming Default = new(
        TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(30));
}

/// <summary>
/// Mantém um trabalhador dedicado que gera e envia quadros ao MCU. Efeitos
/// estáticos são reenviados só de tempos em tempos; efeitos animados rodam a ~20 fps
/// enquanto o app estiver aberto (inclusive minimizado na bandeja).
/// </summary>
public sealed class LightingEngine : IDisposable
{
    private const double FrameIntervalMs = 50.0;
    private const int FaultThreshold = 3;

    private readonly ILightDevice _device;
    private readonly EngineTiming _timing;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly object _gate = new();
    private readonly RgbColor[] _lastFrame = new RgbColor[Effects.LedCount];

    private LightingSettings _settings;
    private long _version;
    private bool _refreshRequested;
    private double _phaseStart;
    private bool _hasWritten;
    private bool _stop;
    private bool _disposed;
    private Thread? _thread;

    public event Action<EngineStatus>? StatusChanged;

    public LightingEngine(ILightDevice device, LightingSettings initialSettings, EngineTiming? timing = null)
    {
        _device = device;
        _timing = timing ?? EngineTiming.Default;
        _settings = initialSettings.Clone();
        _phaseStart = _clock.Elapsed.TotalSeconds;
    }

    public void Start()
    {
        if (_thread is not null)
        {
            return;
        }

        _thread = new Thread(WorkerLoop)
        {
            IsBackground = true,
            Name = "RGBIcraft Lighting",
            Priority = ThreadPriority.AboveNormal,
        };
        _thread.Start();
    }

    /// <summary>Publica novas configurações; o trabalhador aplica o mais breve possível.</summary>
    public void Update(LightingSettings settings)
    {
        lock (_gate)
        {
            if (_stop)
            {
                return;
            }

            var previous = _settings;
            var copy = settings.Clone();
            if (previous.Mode != copy.Mode || (!previous.Power && copy.Power))
            {
                _phaseStart = _clock.Elapsed.TotalSeconds;
            }

            _settings = copy;
            _version++;
            Monitor.PulseAll(_gate);
        }
    }

    /// <summary>
    /// Reenvia o quadro atual e reinicia a janela de repetição. Usado quando a
    /// placa pode ter perdido o estado, como na volta da suspensão.
    /// </summary>
    public void RequestRefresh()
    {
        lock (_gate)
        {
            _refreshRequested = true;
            Monitor.PulseAll(_gate);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        lock (_gate)
        {
            _stop = true;
            Monitor.PulseAll(_gate);
        }

        if (_thread is not null && _thread.IsAlive)
        {
            _thread.Join(TimeSpan.FromSeconds(3));
        }
    }

    private void WorkerLoop()
    {
        var failures = 0;
        var reportedRecovery = false;
        var settleUntil = _clock.Elapsed + _timing.SettleWindow;
        var nextRefresh = TimeSpan.Zero;

        while (true)
        {
            LightingSettings settings;
            long version;
            double phaseStart;
            lock (_gate)
            {
                if (_stop)
                {
                    break;
                }

                settings = _settings;
                version = _version;
                phaseStart = _phaseStart;
                if (_refreshRequested)
                {
                    _refreshRequested = false;
                    settleUntil = _clock.Elapsed + _timing.SettleWindow;
                    nextRefresh = TimeSpan.Zero;
                }
            }

            var elapsed = Math.Max(0.0, _clock.Elapsed.TotalSeconds - phaseStart);
            var frame = Effects.Render(settings, elapsed);
            var animated = settings.Power && EffectCatalog.IsAnimated(settings.Mode);
            var changed = !_hasWritten || !frame.AsSpan().SequenceEqual(_lastFrame);
            var frameStarted = Stopwatch.GetTimestamp();

            if (changed || _clock.Elapsed >= nextRefresh)
            {
                try
                {
                    _device.WriteFrame(Effects.ToWireFrame(frame));
                    frame.CopyTo(_lastFrame, 0);
                    _hasWritten = true;
                    var now = _clock.Elapsed;
                    nextRefresh = now + (now < settleUntil ? _timing.SettleInterval : _timing.KeepAliveInterval);

                    if (failures > 0 || reportedRecovery)
                    {
                        Log.Info(Loc.T("Comunicação com o controlador restabelecida.", "Communication with the controller restored."));
                        failures = 0;
                        reportedRecovery = false;
                        StatusChanged?.Invoke(EngineStatus.Ok);
                    }
                }
                catch (Exception error)
                {
                    failures++;
                    reportedRecovery = true;

                    // Não se sabe o que a placa mostra agora; reenvia mesmo que a cor volte à anterior.
                    nextRefresh = TimeSpan.Zero;
                    if (failures == 1 || failures == FaultThreshold)
                    {
                        Log.Error(Loc.T($"Falha ao enviar quadro ({failures}): {error.Message}", $"Failed to send frame ({failures}): {error.Message}"));
                    }

                    StatusChanged?.Invoke(failures >= FaultThreshold ? EngineStatus.Fault : EngineStatus.Retrying);

                    // Update também acorda a espera; sem o prazo, arrastar um controle a anularia.
                    var retryAt = _clock.Elapsed + TimeSpan.FromMilliseconds(failures >= FaultThreshold ? 1000 : 300);
                    lock (_gate)
                    {
                        while (!_stop && retryAt - _clock.Elapsed is { } wait && wait > TimeSpan.Zero)
                        {
                            Monitor.Wait(_gate, (int)Math.Ceiling(wait.TotalMilliseconds));
                        }
                    }

                    continue;
                }
            }

            lock (_gate)
            {
                if (_stop)
                {
                    break;
                }

                if (animated)
                {
                    var remainingMs = FrameIntervalMs - Stopwatch.GetElapsedTime(frameStarted).TotalMilliseconds;
                    if (remainingMs > 0)
                    {
                        Monitor.Wait(_gate, (int)Math.Ceiling(remainingMs));
                    }
                }
                else
                {
                    while (!_stop && !_refreshRequested && _version == version)
                    {
                        var remaining = nextRefresh - _clock.Elapsed;
                        if (remaining <= TimeSpan.Zero)
                        {
                            break;
                        }

                        Monitor.Wait(_gate, (int)Math.Ceiling(remaining.TotalMilliseconds));
                    }
                }
            }
        }
    }
}
