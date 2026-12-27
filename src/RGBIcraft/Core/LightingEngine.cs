using System.Diagnostics;

namespace RGBIcraft.Core;

public enum EngineStatus
{
    Ok,
    Retrying,
    Fault,
}

/// <summary>
/// Mantém um trabalhador dedicado que gera e envia quadros ao MCU. Efeitos
/// estáticos são escritos uma única vez; efeitos animados rodam a ~20 fps
/// enquanto o app estiver aberto (inclusive minimizado na bandeja).
/// </summary>
public sealed class LightingEngine : IDisposable
{
    private const double FrameIntervalMs = 50.0;
    private const int FaultThreshold = 3;

    private readonly I2cDevice _device;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly object _gate = new();
    private readonly RgbColor[] _lastFrame = new RgbColor[Effects.LedCount];

    private LightingSettings _settings;
    private long _version;
    private double _phaseStart;
    private bool _hasWritten;
    private bool _stop;
    private bool _disposed;
    private Thread? _thread;

    public event Action<EngineStatus>? StatusChanged;

    public LightingEngine(I2cDevice device, LightingSettings initialSettings)
    {
        _device = device;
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
            }

            var elapsed = Math.Max(0.0, _clock.Elapsed.TotalSeconds - phaseStart);
            var frame = Effects.Render(settings, elapsed);
            var animated = settings.Power && EffectCatalog.IsAnimated(settings.Mode);
            var changed = !_hasWritten || !frame.AsSpan().SequenceEqual(_lastFrame);
            var frameStarted = Stopwatch.GetTimestamp();

            if (changed)
            {
                try
                {
                    _device.WriteFrame(Effects.ToWireFrame(frame));
                    frame.CopyTo(_lastFrame, 0);
                    _hasWritten = true;

                    if (failures > 0 || reportedRecovery)
                    {
                        Log.Info("Comunicação com o controlador restabelecida.");
                        failures = 0;
                        reportedRecovery = false;
                        StatusChanged?.Invoke(EngineStatus.Ok);
                    }
                }
                catch (Exception error)
                {
                    failures++;
                    reportedRecovery = true;
                    if (failures == 1 || failures == FaultThreshold)
                    {
                        Log.Error($"Falha ao enviar quadro ({failures}): {error.Message}");
                    }

                    StatusChanged?.Invoke(failures >= FaultThreshold ? EngineStatus.Fault : EngineStatus.Retrying);

                    lock (_gate)
                    {
                        if (_stop)
                        {
                            break;
                        }

                        Monitor.Wait(_gate, failures >= FaultThreshold ? 1000 : 300);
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
                    while (!_stop && _version == version)
                    {
                        Monitor.Wait(_gate, 250);
                    }
                }
            }
        }
    }
}
