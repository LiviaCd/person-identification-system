using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Domain.Organizations;

/// <summary>A company or institution. Its people, cameras and history are seen by nobody else.</summary>
public sealed class Organization : Entity
{
    public const int MaxName = 200;

    public const string DefaultTimeZoneId = "Europe/Chisinau";

    public const int DefaultUnknownImageDays = 30;

    /// <summary>The organization that got everything recorded before there were organizations.</summary>
    public static readonly Guid DefaultId = new("00000000-0000-0000-0000-000000000001");

    public string Name { get; private set; } = string.Empty;

    public OrganizationMode Mode { get; private set; }

    public bool IsActive { get; private set; } = true;

    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <summary>The IANA zone in which access hours and dates are meant.</summary>
    public string TimeZoneId { get; private set; } = DefaultTimeZoneId;

    /// <summary>How long the picture of an unknown person is kept.</summary>
    public int UnknownImageDays { get; private set; } = DefaultUnknownImageDays;

    /// <summary>Required by EF Core materialization.</summary>
    private Organization()
    {
    }

    public static Organization Create(string name, OrganizationMode mode, DateTimeOffset nowUtc)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > MaxName)
        {
            throw new DomainException($"An organization needs a name of at most {MaxName} characters.");
        }

        if (!Enum.IsDefined(mode))
        {
            throw new DomainException("Unknown mode.");
        }

        return new Organization { Name = name.Trim(), Mode = mode, CreatedAtUtc = nowUtc };
    }

    public DateTime LocalTime(DateTimeOffset utc) =>
        TimeZoneInfo.ConvertTime(utc, TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId)).DateTime;
}
