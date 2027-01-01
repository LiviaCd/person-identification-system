using System.ComponentModel.DataAnnotations;
using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Presentation.Pages.Cameras;

/// <summary>The fields of a camera, the same when it is added and when it is edited.</summary>
public sealed class CameraInput
{
    [Required(ErrorMessage = "A name is required."), StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Location { get; set; }

    public CameraKind Kind { get; set; }

    /// <summary>The device number of a webcam or the path of a video file.</summary>
    [StringLength(500)]
    public string? Address { get; set; }

    [StringLength(253)]
    public string? Host { get; set; }

    public string? Port { get; set; }

    [StringLength(200)]
    public string? Path { get; set; }

    [StringLength(100)]
    public string? UserName { get; set; }

    [StringLength(100)]
    public string? Password { get; set; }

    public bool Monitored { get; set; }

    /// <summary>Only in an access control organization.</summary>
    public Guid? ZoneId { get; set; }

    public CameraDirection? Direction { get; set; }

    /// <summary>Filled by the map. Text, so it is read with the invariant culture.</summary>
    public string? Latitude { get; set; }

    public string? Longitude { get; set; }
}
