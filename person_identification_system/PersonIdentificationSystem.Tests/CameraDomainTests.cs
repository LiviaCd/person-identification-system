using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Patterns.Behavioral.Strategy;
using PersonIdentificationSystem.Domain.Patterns.Creational.Builder;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class CameraDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);

    private static Camera Rtsp() =>
        CameraBuilder.Named("  Entrance ").Rtsp("rtsp://user:secret@10.0.0.5:554/stream1?token=abc").At(" Main hall ").Build(Now);

    // Builder

    [Fact]
    public void The_builder_cleans_the_values_and_starts_the_camera_offline()
    {
        var camera = Rtsp();

        Assert.Equal("Entrance", camera.Name);
        Assert.Equal("Main hall", camera.Location);
        Assert.Equal(CameraKind.Rtsp, camera.Kind);
        Assert.Equal(CameraStatus.Offline, camera.Status);
        Assert.Equal(Now, camera.StatusChangedAtUtc);
    }

    [Fact]
    public void The_builder_refuses_a_camera_without_a_name_or_a_source()
    {
        Assert.Throws<DomainException>(() => CameraBuilder.Named(" ").Webcam(0).Build(Now));
        Assert.Throws<DomainException>(() => CameraBuilder.Named("Lab").Build(Now));
    }

    // Strategy

    [Fact]
    public void The_label_never_carries_the_password_or_the_token() =>
        Assert.Equal("rtsp://10.0.0.5:554/stream1", Rtsp().Label);

    [Theory]
    [InlineData(CameraKind.Webcam, "2", "camera 2")]
    [InlineData(CameraKind.HttpStream, "https://cam.local/live.mjpg?key=1", "https://cam.local/live.mjpg")]
    [InlineData(CameraKind.VideoFile, @"C:\videos\entrance.mp4", "entrance.mp4")]
    [InlineData(CameraKind.VideoFile, "/data/videos/lab.avi", "lab.avi")]
    public void Each_kind_shows_a_safe_label(CameraKind kind, string address, string expected)
    {
        var strategy = CameraAddressStrategies.For(kind);

        Assert.Equal(expected, strategy.Label(strategy.Normalize(address)));
    }

    [Theory]
    [InlineData(CameraKind.Webcam, "-1")]
    [InlineData(CameraKind.Webcam, "front door")]
    [InlineData(CameraKind.Webcam, "64")]
    [InlineData(CameraKind.Rtsp, "http://10.0.0.5/stream")]
    [InlineData(CameraKind.Rtsp, "10.0.0.5")]
    [InlineData(CameraKind.HttpStream, "rtsp://10.0.0.5/stream")]
    [InlineData(CameraKind.VideoFile, "notes.txt")]
    public void An_address_that_does_not_fit_the_kind_is_refused(CameraKind kind, string address) =>
        Assert.Throws<DomainException>(() => CameraAddressStrategies.For(kind).Normalize(address));

    // State

    [Fact]
    public void A_camera_goes_offline_connecting_online_and_back()
    {
        var camera = Rtsp();

        camera.BeginConnect(Now.AddSeconds(1));
        Assert.Equal(CameraStatus.Connecting, camera.Status);

        camera.MarkConnected(Now.AddSeconds(2));
        Assert.Equal(CameraStatus.Online, camera.Status);
        Assert.Equal(Now.AddSeconds(2), camera.StatusChangedAtUtc);

        camera.Disconnect(Now.AddSeconds(3));
        Assert.Equal(CameraStatus.Offline, camera.Status);
    }

    [Fact]
    public void A_failed_connection_keeps_the_reason_and_can_be_tried_again()
    {
        var camera = Rtsp();
        camera.BeginConnect(Now);
        camera.MarkFailed("The camera did not answer in time.", Now);

        Assert.Equal(CameraStatus.Failed, camera.Status);
        Assert.Equal("The camera did not answer in time.", camera.LastError);

        camera.BeginConnect(Now);
        Assert.Equal(CameraStatus.Connecting, camera.Status);
        Assert.Null(camera.LastError);
    }

    [Fact]
    public void An_action_that_makes_no_sense_in_the_current_state_is_refused()
    {
        var camera = Rtsp();

        Assert.Throws<DomainException>(() => camera.MarkConnected(Now));
        Assert.Throws<DomainException>(() => camera.MarkFailed("x", Now));
    }

    // Edit

    [Fact]
    public void Changing_the_source_sets_the_camera_offline_again()
    {
        var camera = Rtsp();
        camera.BeginConnect(Now);
        camera.MarkConnected(Now);

        camera.Edit("Entrance", null, CameraKind.HttpStream, "http://10.0.0.9/live", Now.AddMinutes(1));

        Assert.Equal(CameraStatus.Offline, camera.Status);
        Assert.Equal(CameraKind.HttpStream, camera.Kind);
        Assert.Null(camera.Location);
    }

    [Fact]
    public void Renaming_keeps_the_source_and_the_status()
    {
        var camera = Rtsp();
        camera.BeginConnect(Now);
        camera.MarkConnected(Now);

        camera.Edit("Front door", "Outside", null, null, Now);

        Assert.Equal("Front door", camera.Name);
        Assert.Equal(CameraStatus.Online, camera.Status);
    }

    [Fact]
    public void A_kind_without_an_address_is_refused() =>
        Assert.Throws<DomainException>(() => Rtsp().Edit("Entrance", null, CameraKind.Rtsp, null, Now));

    // Position

    [Fact]
    public void A_camera_keeps_the_position_picked_on_the_map()
    {
        var camera = CameraBuilder.Named("Entrance").Webcam(0).AtCoordinates(47.0105, 28.8638).Build(Now);

        Assert.Equal(47.0105, camera.Latitude);
        Assert.Equal(28.8638, camera.Longitude);
    }

    [Theory]
    [InlineData(47.0, null)]
    [InlineData(null, 28.0)]
    [InlineData(91.0, 28.0)]
    [InlineData(-91.0, 28.0)]
    [InlineData(47.0, 181.0)]
    [InlineData(double.NaN, 28.0)]
    public void A_position_with_one_coordinate_or_off_the_globe_is_refused(double? latitude, double? longitude) =>
        Assert.Throws<DomainException>(() => CameraBuilder.Named("Entrance").Webcam(0).AtCoordinates(latitude, longitude).Build(Now));

    [Fact]
    public void Editing_replaces_the_position_and_no_coordinates_clears_it()
    {
        var camera = CameraBuilder.Named("Entrance").Webcam(0).AtCoordinates(47.0, 28.0).Build(Now);

        camera.Edit("Entrance", null, null, null, Now, latitude: 46.5, longitude: 27.5);
        Assert.Equal((46.5, 27.5), (camera.Latitude, camera.Longitude));

        camera.Edit("Entrance", null, null, null, Now);
        Assert.Null(camera.Latitude);
        Assert.Null(camera.Longitude);
    }
}
