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

        public volatile byte[]? Shown;
        public volatile bool Broken;
        public int Writes => Volatile.Read(ref _writes);

        public void WriteFrame(byte[] frame)
        {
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
    public void PowerOffSendsABlackFrame()
    {
        var device = new FakeDevice();
        using var engine = new LightingEngine(device, new LightingSettings { Power = false }, Fast);
        engine.Start();

        Assert.True(Eventually(() => device.Shown is not null));
        Assert.All(device.Shown![Effects.HeaderSize..], value => Assert.Equal(0, value));
    }
}
