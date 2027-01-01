using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Application.Cameras.Commands.CheckCamera;
using PersonIdentificationSystem.Application.Cameras.Commands.RegisterCamera;
using PersonIdentificationSystem.Application.Cameras.Commands.RemoveCamera;
using PersonIdentificationSystem.Application.Cameras.Commands.UpdateCamera;
using PersonIdentificationSystem.Application.Cameras.Queries.GetCameraById;
using PersonIdentificationSystem.Application.Cameras.Queries.ListCameras;
using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Application.Patterns.Behavioral.Observer;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class CameraCommandTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);

    private readonly FakeCameras _cameras = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeClock _clock = new();
    private readonly RecordingObserver _observer = new();

    private ICameraEventPublisher Events => new CameraSubject(
        [_observer], Microsoft.Extensions.Logging.Abstractions.NullLogger<CameraSubject>.Instance);

    private Task<Guid> Register(string name = "Entrance", string address = "rtsp://10.0.0.5/stream") =>
        new RegisterCameraCommandHandler(_cameras, _unitOfWork, _clock, Events, FakePlacement.PublicSafety())
            .Handle(new RegisterCameraCommand(name, CameraKind.Rtsp, address, "Hall"), default);

    [Fact]
    public async Task Registering_saves_the_camera_and_tells_the_observers()
    {
        var id = await Register();

        Assert.Equal("Entrance", Assert.Single(_cameras.Items).Name);
        Assert.Equal(1, _unitOfWork.Saves);
        var change = Assert.Single(_observer.Changes);
        Assert.Equal(CameraChangeKind.Registered, change.Kind);
        Assert.Equal(id, change.CameraId);
    }

    [Fact]
    public async Task A_name_already_used_is_refused_ignoring_case()
    {
        await Register("Entrance");

        await Assert.ThrowsAsync<DomainException>(() => Register("ENTRANCE", "rtsp://10.0.0.6/other"));
        Assert.Single(_cameras.Items);
    }

    [Fact]
    public async Task An_observer_that_fails_does_not_stop_the_command()
    {
        var subject = new CameraSubject(
            [new FailingObserver(), _observer],
            Microsoft.Extensions.Logging.Abstractions.NullLogger<CameraSubject>.Instance);

        await new RegisterCameraCommandHandler(_cameras, _unitOfWork, _clock, subject, FakePlacement.PublicSafety())
            .Handle(new RegisterCameraCommand("Lab", CameraKind.Webcam, "0", null), default);

        Assert.Single(_observer.Changes);
    }

    [Fact]
    public async Task Updating_changes_the_name_and_tells_the_observers()
    {
        var id = await Register();

        await new UpdateCameraCommandHandler(_cameras, _unitOfWork, _clock, Events, FakePlacement.PublicSafety())
            .Handle(new UpdateCameraCommand(id, "Front door", null, null, null), default);

        Assert.Equal("Front door", _cameras.Items.Single().Name);
        Assert.Equal(CameraChangeKind.Updated, _observer.Changes.Last().Kind);
    }

    [Fact]
    public async Task Updating_to_the_name_of_another_camera_is_refused()
    {
        await Register("Entrance");
        var other = await Register("Lab", "rtsp://10.0.0.6/other");

        await Assert.ThrowsAsync<DomainException>(() =>
            new UpdateCameraCommandHandler(_cameras, _unitOfWork, _clock, Events, FakePlacement.PublicSafety())
                .Handle(new UpdateCameraCommand(other, "entrance", null, null, null), default));
    }

    [Fact]
    public async Task Removing_deletes_the_camera_and_tells_the_observers()
    {
        var id = await Register();

        await new RemoveCameraCommandHandler(_cameras, _unitOfWork, Events).Handle(new RemoveCameraCommand(id), default);

        Assert.Empty(_cameras.Items);
        Assert.Equal(CameraChangeKind.Removed, _observer.Changes.Last().Kind);
    }

    [Fact]
    public async Task A_camera_that_does_not_exist_is_reported()
    {
        await Assert.ThrowsAsync<CameraNotFoundException>(() =>
            new RemoveCameraCommandHandler(_cameras, _unitOfWork, Events).Handle(new RemoveCameraCommand(Guid.NewGuid()), default));
        await Assert.ThrowsAsync<CameraNotFoundException>(() =>
            new GetCameraByIdQueryHandler(_cameras).Handle(new GetCameraByIdQuery(Guid.NewGuid()), default));
    }

    [Fact]
    public async Task A_reachable_camera_becomes_online()
    {
        var id = await Register();

        var dto = await new CheckCameraCommandHandler(_cameras, [new FakeProbe(CameraKind.Rtsp, new CameraProbeResult(true))], _unitOfWork, _clock, Events)
            .Handle(new CheckCameraCommand(id), default);

        Assert.Equal(CameraStatus.Online, dto.Status);
        Assert.Equal(CameraChangeKind.StatusChanged, _observer.Changes.Last().Kind);
    }

    [Fact]
    public async Task An_unreachable_camera_fails_with_the_reason()
    {
        var id = await Register();

        var dto = await new CheckCameraCommandHandler(_cameras, [new FakeProbe(CameraKind.Rtsp, new CameraProbeResult(false, "No answer."))], _unitOfWork, _clock, Events)
            .Handle(new CheckCameraCommand(id), default);

        Assert.Equal(CameraStatus.Failed, dto.Status);
        Assert.Equal("No answer.", dto.LastError);
    }

    [Fact]
    public async Task A_kind_without_a_probe_cannot_be_checked()
    {
        var id = await Register();

        await Assert.ThrowsAsync<DomainException>(() =>
            new CheckCameraCommandHandler(_cameras, [], _unitOfWork, _clock, Events).Handle(new CheckCameraCommand(id), default));
    }

    [Fact]
    public async Task The_list_and_the_details_never_show_the_address()
    {
        var id = await Register("Entrance", "rtsp://user:secret@10.0.0.5/stream?token=abc");

        var list = await new ListCamerasQueryHandler(_cameras).Handle(new ListCamerasQuery(), default);
        var one = await new GetCameraByIdQueryHandler(_cameras).Handle(new GetCameraByIdQuery(id), default);

        Assert.Equal("rtsp://10.0.0.5/stream", Assert.Single(list).Source);
        Assert.DoesNotContain("secret", System.Text.Json.JsonSerializer.Serialize(one));
    }

    private sealed class FakeCameras : ICameraRepository
    {
        public Task<IReadOnlyList<Camera>> GetAllOfAllOrganizationsAsync(CancellationToken cancellationToken) => GetAllAsync(cancellationToken);
        public Task<Guid?> FindOrganizationAsync(Guid cameraId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public List<Camera> Items { get; } = [];

        public Task<Camera?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Items.FirstOrDefault(c => c.Id == id));

        public Task<IReadOnlyList<Camera>> GetAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Camera>>(Items.OrderBy(c => c.Name).ToList());

        public Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken) =>
            Task.FromResult(Items.Any(c => c.Id != exceptId && string.Equals(c.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)));

        public void Add(Camera camera) => Items.Add(camera);

        public void Remove(Camera camera) => Items.Remove(camera);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int Saves { get; private set; }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            Saves++;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeClock : IDateTimeProvider
    {
        public DateTimeOffset UtcNow => Now;
    }

    private sealed class RecordingObserver : ICameraObserver
    {
        public List<CameraChange> Changes { get; } = [];

        public Task OnCameraChangedAsync(CameraChange change, CancellationToken cancellationToken)
        {
            Changes.Add(change);
            return Task.CompletedTask;
        }
    }

    private sealed class FailingObserver : ICameraObserver
    {
        public Task OnCameraChangedAsync(CameraChange change, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("boom");
    }

    private sealed class FakeProbe(CameraKind kind, CameraProbeResult result) : ICameraProbe
    {
        public CameraKind Kind => kind;

        public Task<CameraProbeResult> CheckAsync(string address, CancellationToken cancellationToken) => Task.FromResult(result);
    }
}
