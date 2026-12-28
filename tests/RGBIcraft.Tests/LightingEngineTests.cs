using RGBIcraft.Core;
using Xunit;

namespace RGBIcraft.Tests;

public class LightingEngineTests
{
    private static readonly EngineTiming Fast = new(
        TimeSpan.FromMilliseconds(300), TimeSpan.FromMilliseconds(20), TimeSpan.FromMilliseconds(400));

    /// <summary>Aceita tudo sem erro, mas só "acende" depois de ignorar N quadros.</summary>
    private sealed class FakeDevice(int ignoredFrames = 0) : ILightDevice
    {
        private int _ignored = ignoredFrames;
        private int _writes;
        private int _attempts;

        public volatile byte[]? Shown;
        public volatile bool Broken;
        public int Writes => Volatile.Read(ref _writes);
        public int Attempts => Volatile.Read(ref _attempts);

        public void WriteFrame(byte[] frame)
        {
            Interlocked.Increment(ref _attempts);
            if (Broken)
            {
                throw new IOException("sem resposta");
            }

            Interlocked.Increment(ref _writes);
            if (_ignored-- <= 0)
            {
                Shown = frame;
            }
        }
    }

    private static bool Eventually(Func<bool> condition, int timeoutMs = 3000) =>
        SpinWait.SpinUntil(condition, timeoutMs);

    [Fact]
    public void StaticColorIsShownEvenIfTheFirstFramesAreIgnored()
    {
        var device = new FakeDevice(ignoredFrames: 3);
        using var engine = new LightingEngine(device, new LightingSettings(), Fast);
        engine.Start();

        Assert.True(Eventually(() => device.Shown is not null));
        Assert.Equal([0x00, 0x53, 0x02, 0x1E, 0x00, 0x00, 0xFF, 0x00], device.Shown![..8]);
    }

    [Fact]
    public void RefreshRestoresTheColorAfterTheBoardLosesIt()
    {
        var device = new FakeDevice();
        var never = new EngineTiming(TimeSpan.Zero, TimeSpan.FromHours(1), TimeSpan.FromHours(1));
        using var engine = new LightingEngine(device, new LightingSettings(), never);
        engine.Start();
        Assert.True(Eventually(() => device.Shown is not null));

        device.Shown = null;
        engine.RequestRefresh();

        Assert.True(Eventually(() => device.Shown is not null));
    }

    [Fact]
    public void StaticColorSlowsDownAfterTheSettleWindow()
    {
        var device = new FakeDevice();
        using var engine = new LightingEngine(device, new LightingSettings(), Fast);
        engine.Start();
        Thread.Sleep(600);

        var before = device.Writes;
        Thread.Sleep(1000);

        Assert.InRange(device.Writes - before, 1, 4);
    }

    [Fact]
    public void ReportsFaultAndRecovers()
    {
        var device = new FakeDevice { Broken = true };
        var statuses = new System.Collections.Concurrent.ConcurrentQueue<EngineStatus>();
        using var engine = new LightingEngine(device, new LightingSettings(), Fast);
        engine.StatusChanged += statuses.Enqueue;
        engine.Start();
        Assert.True(Eventually(() => statuses.Contains(EngineStatus.Fault)));

        device.Broken = false;

        Assert.True(Eventually(() => statuses.Contains(EngineStatus.Ok)));
        Assert.NotNull(device.Shown);
    }

    [Fact]
    public void ChangingSettingsDoesNotSkipTheWaitAfterAFailure()
    {
        var device = new FakeDevice { Broken = true };
        using var engine = new LightingEngine(device, new LightingSettings(), Fast);
        engine.Start();
        Assert.True(Eventually(() => device.Attempts > 0));

        // Como arrastar um controle: muitas alterações dentro da espera de 300 ms.
        for (var i = 0; i < 20; i++)
        {
            engine.Update(new LightingSettings { Brightness = i });
            Thread.Sleep(5);
        }

        Assert.InRange(device.Attempts, 1, 3);
    }

    [Fact]
    public void GoingBackToThePreviousColorAfterAFailureResendsIt()
    {
        var device = new FakeDevice();
        var statuses = new System.Collections.Concurrent.ConcurrentQueue<EngineStatus>();
        var never = new EngineTiming(TimeSpan.Zero, TimeSpan.FromHours(1), TimeSpan.FromHours(1));
        using var engine = new LightingEngine(device, new LightingSettings(), never);
        engine.StatusChanged += statuses.Enqueue;
        engine.Start();
        Assert.True(Eventually(() => device.Shown is not null));

        device.Broken = true;
        engine.Update(new LightingSettings { PrimaryColor = new RgbColor(0, 0, 0xFF) });
        Assert.True(Eventually(() => statuses.Contains(EngineStatus.Retrying)));
        engine.Update(new LightingSettings());
        device.Broken = false;

        Assert.True(Eventually(() => statuses.Contains(EngineStatus.Ok)));
        Assert.Equal(2, device.Writes);
    }

    [Fact]
    public void PowerOffSendsABlackFrame()
    {
        var device = new FakeDevice();
        using var engine = new LightingEngine(device, new LightingSettings { Power = false }, Fast);
        engine.Start();

        Assert.True(Eventually(() => device.Shown is not null));
        Assert.All(device.Shown![Effects.HeaderSize..], value => Assert.Equal(0, value));
    }
}
