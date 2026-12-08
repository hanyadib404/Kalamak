using Kalamak.Domain.Common;

namespace Kalamak.Domain.Centers;

public sealed class SpecialistSchedule : BaseEntity
{
    public Guid SpecialistId { get; set; }
    public byte DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public int BufferMinutes { get; set; }
    public Specialist Specialist { get; set; } = null!;
}

public sealed class SpecialistTimeOff : BaseEntity
{
    public Guid SpecialistId { get; set; }
    public DateTimeOffset StartAtUtc { get; set; }
    public DateTimeOffset EndAtUtc { get; set; }
    public string? Reason { get; set; }
    public Specialist Specialist { get; set; } = null!;
}

public sealed class SpecialistAvailability : BaseEntity
{
    public Guid SpecialistId { get; set; }
    public DateTimeOffset StartAtUtc { get; set; }
    public DateTimeOffset EndAtUtc { get; set; }
    public bool IsAvailable { get; set; } = true;
    public Specialist Specialist { get; set; } = null!;
}
