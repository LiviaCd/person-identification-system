using Microsoft.Extensions.Logging.Abstractions;
using PersonIdentificationSystem.Contracts.Vision;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Patterns.Creational.Builder;
using PersonIdentificationSystem.Vision.Cameras;
using PersonIdentificationSystem.Vision.Sessions;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class MonitoredCameraTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 20, 0, 0, TimeSpan.Zero);
    private static readonly Guid Id = Guid.NewGuid();

    private readonly CameraRegistry _registry = new();
    private readonly FakeSessions _sessions = new();

    private MonitoredCameraStarter Starter => new(_registry, _sessions, NullLogger<MonitoredCameraStarter>.Instance);

    // Domain

    [Fact]
    public void A_camera_is_not_monitored_unless_asked_and_editing_can_change_it()
    {
        var camera = CameraBuilder.Named("Entrance").Webcam(0).Build(Now);
        Assert.False(camera.Monitored);

        camera.Edit("Entrance", null, null, null, Now, monitored: true);
        Assert.True(camera.Monitored);

        camera.Edit("Entrance", null, null, null, Now);
        Assert.True(camera.Monitored); // left out: kept

        camera.Edit("Entrance", null, null, null, Now, monitored: false);
        Assert.False(camera.Monitored);
    }

    // The starter

    [Fact]
    public async Task A_monitored_camera_without_a_session_gets_one()
    {
        _registry.Set(new CameraRegistration(Id, "Entrance", "rtsp://10.0.0.5/a", Monitored: true));

        await Starter.EnsureSessionsAsync(Now);

        var started = Assert.Single(_sessions.Started);
        Assert.Equal(("rtsp://10.0.0.5/a", Id, "Entrance"), started);
    }

    [Fact]
    public async Task A_camera_that_is_not_monitored_is_left_alone()
    {
        _registry.Set(new CameraRegistration(Id, "Entrance", "0"));

        await Starter.EnsureSessionsAsync(Now);

        Assert.Empty(_sessions.Started);
    }

    [Fact]
    public async Task A_camera_with_a_running_session_is_not_started_again()
    {
        _registry.Set(new CameraRegistration(Id, "Entrance", "0", Monitored: true));
        _sessions.Running = Guid.NewGuid();

        await Starter.EnsureSessionsAsync(Now);

        Assert.Empty(_sessions.Started);
    }

    [Fact]
    public async Task A_session_that_ended_is_cleared_and_started_again()
    {
        _registry.Set(new CameraRegistration(Id, "Entrance", "0", Monitored: true));

        await Starter.EnsureSessionsAsync(Now);

        Assert.Equal(Id, Assert.Single(_sessions.Cleared));
        Assert.Single(_sessions.Started);
    }

    [Fact]
    public async Task A_camera_that_cannot_be_opened_is_tried_again_only_after_a_while()
    {
        _registry.Set(new CameraRegistration(Id, "Entrance", "rtsp://user:secret@10.0.0.5/a", Monitored: true));
        _sessions.Fail = true;
        var starter = Starter;

        await starter.EnsureSessionsAsync(Now);
        await starter.EnsureSessionsAsync(Now.AddSeconds(5));
        Assert.Equal(1, _sessions.Attempts);

        _sessions.Fail = false;
        await starter.EnsureSessionsAsync(Now + MonitoredCameraStarter.RetryAfter);
        Assert.Equal(2, _sessions.Attempts);
        Assert.Single(_sessions.Started);
    }

    // The synchronizer

    [Fact]
    public void Turning_monitoring_off_stops_the_sessions_of_the_camera()
    {
        var synchronizer = new CameraSynchronizer(_registry, _sessions);
        synchronizer.Apply(new CameraRegistration(Id, "Entrance", "0", Monitored: true));

        synchronizer.Apply(new CameraRegistration(Id, "Entrance", "0", Monitored: false));

        Assert.Equal(Id, Assert.Single(_sessions.Stopped));
    }

    [Fact]
    public void Turning_monitoring_on_does_not_stop_anything()
    {
        var synchronizer = new CameraSynchronizer(_registry, _sessions);
        synchronizer.Apply(new CameraRegistration(Id, "Entrance", "0"));

        synchronizer.Apply(new CameraRegistration(Id, "Entrance", "0", Monitored: true));

        Assert.Empty(_sessions.Stopped);
    }

    private sealed class FakeSessions : ILiveIdentificationSessionManager
    {
        public Guid? FindOrganization(Guid sessionId) => null;
        public Guid? Running { get; set; }
        public bool Fail { get; set; }
        public int Attempts { get; private set; }
        public List<(string Source, Guid? CameraId, string? Label)> Started { get; } = [];
        public List<Guid> Cleared { get; } = [];
        public List<Guid> Stopped => Cleared;

        public Guid? FindRunningSession(Guid cameraId) => Running;

        public int StopSessionsOfCamera(Guid cameraId)
        {
            Cleared.Add(cameraId);
            return 0;
        }

        public Guid StartSession(string videoSource, Guid? cameraId = null, string? label = null, Guid organizationId = default)
        {
            Attempts++;
            if (Fail)
            {
                throw new VideoSourceNotAvailableException(videoSource);
            }

            Started.Add((videoSource, cameraId, label));
            return Guid.NewGuid();
        }

        public LiveSessionSnapshot? GetSnapshot(Guid sessionId) => throw new NotSupportedException();
        public byte[]? GetLatestFrame(Guid sessionId) => throw new NotSupportedException();
        public IAsyncEnumerable<byte[]> StreamFramesAsync(Guid sessionId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public bool StopSession(Guid sessionId) => throw new NotSupportedException();
    }
}
