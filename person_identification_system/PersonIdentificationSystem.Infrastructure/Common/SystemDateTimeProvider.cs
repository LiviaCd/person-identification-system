using PersonIdentificationSystem.Application.Common.Interfaces;

namespace PersonIdentificationSystem.Infrastructure.Common;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
