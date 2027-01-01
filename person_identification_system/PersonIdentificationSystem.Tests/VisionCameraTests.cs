using Microsoft.Extensions.Options;
using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Application.Patterns.Behavioral.Observer;
using PersonIdentificationSystem.Contracts.Vision;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Patterns.Creational.Builder;
using PersonIdentificationSystem.Infrastructure.Video;
using PersonIdentificationSystem.Vision.Cameras;
using PersonIdentificationSystem.Vision.Sessions;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class VisionCameraTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Id = Guid.NewGuid();

    // The observer on the Dashboard

    [Theory]
    [InlineData(CameraChangeKind.Registered)]
    [InlineData(CameraChangeKind.Updated)]
    public async Task A_new_or_changed_camera_is_sent_to_Vision_with_its_address(CameraChangeKind kind)
    {
        var camera = CameraBuilder.Named("Entrance").Rtsp("rtsp://user:secret@10.0.0.5/stream").Build(Now);
        var vision = new FakeVision();

        await new VisionCameraObserver(new FakeCameras(camera), vision).OnCameraChangedAsync(
            new CameraChange(kind, camera.Id, camera.Name, camera.Kind, camera.Status), default);

        var sent = Assert.Single(vision.Set);
        Assert.Equal(new CameraRegistration(camera.Id, "Entrance", "rtsp://user:secret@10.0.0.5/stream"), sent);
    }

    [Fact]
    public async Task A_removed_camera_is_removed_from_Vision()
    {
        var vision = new FakeVision();

        await new VisionCameraObserver(new FakeCameras(), vision).OnCameraChangedAsync(
            new CameraChange(CameraChangeKind.Removed, Id, "Entrance", CameraKind.Rtsp, CameraStatus.Offline), default);

        Assert.Equal(Id, Assert.Single(vision.Removed));
    }

    [Fact]
    public async Task A_status_change_is_not_sent_to_Vision()
    {
        var camera = CameraBuilder.Named("Entrance").Webcam(0).Build(Now);
        var vision = new FakeVision();

        await new VisionCameraObserver(new FakeCameras(camera), vision).OnCameraChangedAsync(
            new CameraChange(CameraChangeKind.StatusChanged, camera.Id, camera.Name, camera.Kind, camera.Status), default);

        Assert.Empty(vision.Set);
        Assert.Empty(vision.Removed);
    }

    // The client

    [Fact]
    public async Task The_client_signs_in_with_the_key_and_uses_the_agreed_paths()
    {
        var handler = new RecordingHandler();
        var client = new HttpVisionCameraClient(
            new HttpClient(handler), Options.Create(new VisionOptions { Url = "http://vision:8080", ApiKey = "key" }));

        await client.SetAsync(new CameraRegistration(Id, "Entrance", "0"), default);
        await client.RemoveAsync(Id, default);
        await client.ReplaceAllAsync([], default);

        Assert.Equal(
            [
                (HttpMethod.Put, $"/api/cameras/{Id}"),
                (HttpMethod.Delete, $"/api/cameras/{Id}"),
                (HttpMethod.Put, "/api/cameras"),
            ],
            handler.Requests.Select(r => (r.Method, r.RequestUri!.AbsolutePath)));
        Assert.All(handler.Requests, r => Assert.Equal("key", r.Headers.GetValues("X-Api-Key").Single()));
    }

    [Fact]
    public async Task The_client_refuses_to_run_without_the_address_of_Vision()
    {
        var client = new HttpVisionCameraClient(new HttpClient(new RecordingHandler()), Options.Create(new VisionOptions()));

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.RemoveAsync(Id, default));
    }

    // Vision

    [Fact]
    public void A_changed_source_stops_the_sessions_of_the_camera_and_the_same_source_does_not()
    {
        var sessions = new FakeSessions();
        var synchronizer = new CameraSynchronizer(new CameraRegistry(), sessions);

        synchronizer.Apply(new CameraRegistration(Id, "Entrance", "rtsp://10.0.0.5/a"));
        synchronizer.Apply(new CameraRegistration(Id, "Front door", "rtsp://10.0.0.5/a"));
        Assert.Empty(sessions.Stopped);

        synchronizer.Apply(new CameraRegistration(Id, "Front door", "rtsp://10.0.0.5/b"));
        Assert.Equal(Id, Assert.Single(sessions.Stopped));
    }

    [Fact]
    public void A_removed_camera_stops_its_sessions_and_is_forgotten()
    {
        var registry = new CameraRegistry();
        var sessions = new FakeSessions();
        var synchronizer = new CameraSynchronizer(registry, sessions);
        synchronizer.Apply(new CameraRegistration(Id, "Entrance", "0"));

        synchronizer.Remove(Id);

        Assert.Null(registry.Find(Id));
        Assert.Equal(Id, Assert.Single(sessions.Stopped));
    }

    [Fact]
    public void Replacing_the_list_stops_only_the_sessions_of_cameras_that_went_or_changed()
    {
        var kept = Guid.NewGuid();
        var changed = Guid.NewGuid();
        var gone = Guid.NewGuid();
        var sessions = new FakeSessions();
        var synchronizer = new CameraSynchronizer(new CameraRegistry(), sessions);
        synchronizer.ReplaceAll(
        [
            new CameraRegistration(kept, "A", "0"),
            new CameraRegistration(changed, "B", "1"),
            new CameraRegistration(gone, "C", "2"),
        ]);

        synchronizer.ReplaceAll(
        [
            new CameraRegistration(kept, "A", "0"),
            new CameraRegistration(changed, "B", "9"),
        ]);

        Assert.Equal(new HashSet<Guid> { changed, gone }, sessions.Stopped.ToHashSet());
        Assert.Equal(2, sessions.Stopped.Count);
    }

    private sealed class FakeCameras(params Camera[] cameras) : ICameraRepository
    {
        public Task<IReadOnlyList<Camera>> GetAllOfAllOrganizationsAsync(CancellationToken cancellationToken) => GetAllAsync(cancellationToken);
        public Task<Guid?> FindOrganizationAsync(Guid cameraId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Camera?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(cameras.FirstOrDefault(c => c.Id == id));
        public Task<IReadOnlyList<Camera>> GetAllAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Camera>>(cameras);
        public Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public void Add(Camera camera) => throw new NotSupportedException();
        public void Remove(Camera camera) => throw new NotSupportedException();
    }

    private sealed class FakeVision : IVisionCameraClient
    {
        public List<CameraRegistration> Set { get; } = [];
        public List<Guid> Removed { get; } = [];

        Task IVisionCameraClient.SetAsync(CameraRegistration camera, CancellationToken cancellationToken)
        {
            Set.Add(camera);
            return Task.CompletedTask;
        }

        public Task RemoveAsync(Guid cameraId, CancellationToken cancellationToken)
        {
            Removed.Add(cameraId);
            return Task.CompletedTask;
        }

        public Task ReplaceAllAsync(IReadOnlyList<CameraRegistration> cameras, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.NoContent));
        }
    }

    private sealed class FakeSessions : ILiveIdentificationSessionManager
    {
        public Guid? FindOrganization(Guid sessionId) => null;
        public List<Guid> Stopped { get; } = [];

        public int StopSessionsOfCamera(Guid cameraId)
        {
            Stopped.Add(cameraId);
            return 1;
        }

        public Guid? FindRunningSession(Guid cameraId) => throw new NotSupportedException();
        public Guid StartSession(string videoSource, Guid? cameraId = null, string? label = null, Guid organizationId = default) => throw new NotSupportedException();
        public LiveSessionSnapshot? GetSnapshot(Guid sessionId) => throw new NotSupportedException();
        public byte[]? GetLatestFrame(Guid sessionId) => throw new NotSupportedException();
        public IAsyncEnumerable<byte[]> StreamFramesAsync(Guid sessionId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public bool StopSession(Guid sessionId) => throw new NotSupportedException();
    }
}
