using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Patterns.Creational.Builder;
using PersonIdentificationSystem.Persistence;
using PersonIdentificationSystem.Persistence.Repositories;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class CameraRepositoryTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly AppDbContext _db;
    private readonly CameraRepository _cameras;

    public CameraRepositoryTests()
    {
        _connection.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options, new FakeOrganization());
        _db.Database.EnsureCreated();
        _cameras = new CameraRepository(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task A_camera_is_stored_and_read_back_with_its_state()
    {
        var camera = CameraBuilder.Named("Entrance").Rtsp("rtsp://10.0.0.5/stream").At("Hall").AtCoordinates(47.0105, 28.8638).Build(Now);
        camera.BeginConnect(Now);
        camera.MarkFailed("No answer.", Now);
        _cameras.Add(camera);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        var read = await _cameras.GetByIdAsync(camera.Id, default);

        Assert.NotNull(read);
        Assert.Equal(CameraStatus.Failed, read.Status);
        Assert.Equal("No answer.", read.LastError);
        Assert.Equal((47.0105, 28.8638), (read.Latitude, read.Longitude));
        Assert.Equal("rtsp://10.0.0.5/stream", read.Label);
    }

    [Fact]
    public async Task The_name_check_ignores_case_and_can_skip_one_camera()
    {
        var camera = CameraBuilder.Named("Entrance").Webcam(0).Build(Now);
        _cameras.Add(camera);
        await _db.SaveChangesAsync();

        Assert.True(await _cameras.NameExistsAsync("ENTRANCE", null, default));
        Assert.False(await _cameras.NameExistsAsync("ENTRANCE", camera.Id, default));
        Assert.False(await _cameras.NameExistsAsync("Lab", null, default));
    }

    [Fact]
    public async Task The_list_is_ordered_by_name()
    {
        _cameras.Add(CameraBuilder.Named("Lab").Webcam(1).Build(Now));
        _cameras.Add(CameraBuilder.Named("Entrance").Webcam(0).Build(Now));
        await _db.SaveChangesAsync();

        Assert.Equal(["Entrance", "Lab"], (await _cameras.GetAllAsync(default)).Select(c => c.Name));
    }
}
