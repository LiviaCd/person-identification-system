using PersonIdentificationDashboard.Application.Common.Interfaces;

namespace PersonIdentificationDashboard.Infrastructure.Common;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
