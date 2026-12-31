using Xunit;
using Microsoft.Extensions.Logging.Abstractions;
using PersonIdentificationSystem.Vision.Sessions;
using PersonIdentificationSystem.Vision.Sources;

namespace PersonIdentificationSystem.Tests;

public sealed class CameraSingleConnectionTests
{
    [Fact]
    public async Task Asking_for_a_camera_while_it_is_opening_does_not_connect_twice()
    {
        using var factory = new SlowFactory();
        using var manager = new LiveIdentificationSessionManager(
            factory, null!, null!, NullLogger<LiveIdentificationSessionManager>.Instance);
        var camera = Guid.NewGuid();

        var first = Task.Run(() => manager.StartSession("source", camera, "Entrance"));
        Assert.True(factory.Opening.Wait(TimeSpan.FromSeconds(5)));
        var second = Task.Run(() => manager.StartSession("source", camera, "Entrance"));
        await Task.Delay(200);
        factory.Connect.Set();
        var ids = await Task.WhenAll(first, second);

        Assert.Equal(1, factory.Opened);
        Assert.Equal(ids[0], ids[1]);

        factory.EndStream.Set();
    }

    private sealed class SlowFactory : IVideoFrameSourceFactory, IDisposable
    {
        private int _opened;

        public ManualResetEventSlim Opening { get; } = new();

        public ManualResetEventSlim Connect { get; } = new();

        public ManualResetEventSlim EndStream { get; } = new();

        public int Opened => _opened;

        public IVideoFrameSource Open(string source)
        {
            Interlocked.Increment(ref _opened);
            Opening.Set();
            Connect.Wait(TimeSpan.FromSeconds(5));
            return new SilentSource(EndStream);
        }

        public void Dispose() => EndStream.Set();
    }

    /// <summary>A connected stream that sends nothing until the test ends it.</summary>
    private sealed class SilentSource(ManualResetEventSlim end) : IVideoFrameSource
    {
        public TimeSpan? FrameInterval => null;

        public bool TryReadFrame(out VideoFrame frame)
        {
            end.Wait(TimeSpan.FromSeconds(5));
            frame = null!;
            return false;
        }

        public void Dispose()
        {
        }
    }
}
