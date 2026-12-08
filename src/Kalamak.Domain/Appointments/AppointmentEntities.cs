using Kalamak.Domain.Common;
using Kalamak.Domain.Centers;
using Kalamak.Domain.Children;
using Kalamak.Domain.Identity;

namespace Kalamak.Domain.Appointments;

public sealed class TherapyRoom : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public sealed class Appointment : BaseEntity
{
    public Guid ParentId { get; set; }
    public Guid ChildId { get; set; }
    public Guid CenterId { get; set; }
    public Guid SpecialistId { get; set; }
    public Guid ServiceId { get; set; }
    public Guid? RoomId { get; set; }
    public Guid? IdempotencyKey { get; set; }
    public DateTimeOffset StartAtUtc { get; set; }
    public DateTimeOffset EndAtUtc { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    public string? ParentNotes { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public ApplicationUser Parent { get; set; } = null!;
    public Child Child { get; set; } = null!;
    public Center Center { get; set; } = null!;
    public Specialist Specialist { get; set; } = null!;
    public Service Service { get; set; } = null!;
    public TherapyRoom? Room { get; set; }
}

public sealed class AppointmentStatusHistory : BaseEntity
{
    public Guid AppointmentId { get; set; }
    public AppointmentStatus FromStatus { get; set; }
    public AppointmentStatus ToStatus { get; set; }
    public Guid? ChangedByUserId { get; set; }
    public string? Reason { get; set; }
    public Appointment Appointment { get; set; } = null!;
}

public sealed class AppointmentReminder : BaseEntity
{
    public Guid AppointmentId { get; set; }
    public ReminderType Type { get; set; }
    public DateTimeOffset ScheduledAtUtc { get; set; }
    public DateTimeOffset? SentAtUtc { get; set; }
    public bool IsCancelled { get; set; }
    public Appointment Appointment { get; set; } = null!;
}
