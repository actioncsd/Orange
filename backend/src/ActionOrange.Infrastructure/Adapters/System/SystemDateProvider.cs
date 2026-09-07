using ActionOrange.Application.Ports.Outbound;

namespace ActionOrange.Infrastructure.Adapters.System;

public class SystemDateProvider : IDateProvider
{
    public DateOnly Today() => DateOnly.FromDateTime(DateTime.UtcNow);

    public DateTime AgoraUtc() => DateTime.UtcNow;
}
