using GetWorkDone.Domain.SharedKernel;

namespace GetWorkDone.Infrastructure.Time;

/// <summary>System clock. The only place in the codebase that reads wall-clock time.</summary>
public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
