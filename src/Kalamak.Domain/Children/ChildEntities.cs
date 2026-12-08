using Kalamak.Domain.Common;
using Kalamak.Domain.Identity;

namespace Kalamak.Domain.Children;

public sealed class Child : BaseEntity
{
    public Guid PrimaryGuardianId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public Gender Gender { get; set; }
    public string? ProfilePictureUrl { get; set; }
    public string? ParentNotes { get; set; }
    public string? MedicalHistory { get; set; }
    public bool ConsentCaptured { get; set; }
    public DateTimeOffset? ConsentCapturedAt { get; set; }
    public ApplicationUser PrimaryGuardian { get; set; } = null!;
    public ICollection<ChildProfile> Profiles { get; set; } = new List<ChildProfile>();
    public ICollection<ChildGuardian> Guardians { get; set; } = new List<ChildGuardian>();
}

public sealed class ChildProfile : BaseEntity
{
    public Guid ChildId { get; set; }
    public string PreferredLanguage { get; set; } = "ar";
    public string? DevelopmentNotes { get; set; }
    public Child Child { get; set; } = null!;
}

public sealed class ChildGuardian : BaseEntity
{
    public Guid ChildId { get; set; }
    public Guid UserId { get; set; }
    public GuardianRelation Relation { get; set; }
    public bool CanBookAppointments { get; set; } = true;
    public bool CanViewReports { get; set; } = true;
    public Child Child { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}

public sealed class ChildEvaluation : BaseEntity
{
    public Guid ChildId { get; set; }
    public Guid SpecialistId { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string FindingsJson { get; set; } = "{}";
    public Child Child { get; set; } = null!;
}

public sealed class TherapyGoal : BaseEntity
{
    public Guid ChildId { get; set; }
    public Guid SpecialistId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateOnly? TargetDate { get; set; }
    public bool IsCompleted { get; set; }
    public Child Child { get; set; } = null!;
}

public sealed class TherapyProgress : BaseEntity
{
    public Guid ChildId { get; set; }
    public Guid SpecialistId { get; set; }
    public Guid? AppointmentId { get; set; }
    public int Score { get; set; }
    public string Notes { get; set; } = string.Empty;
    public DateTimeOffset RecordedAt { get; set; } = DateTimeOffset.UtcNow;
    public Child Child { get; set; } = null!;
}

public sealed class SessionReport : BaseEntity
{
    public Guid ChildId { get; set; }
    public Guid SpecialistId { get; set; }
    public Guid AppointmentId { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string? PrivateNotes { get; set; }
    public string? AttachmentUrl { get; set; }
    public Child Child { get; set; } = null!;
}

public sealed class HomeAssignment : BaseEntity
{
    public Guid ChildId { get; set; }
    public Guid SpecialistId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Instructions { get; set; } = string.Empty;
    public DateOnly? DueDate { get; set; }
    public bool IsCompleted { get; set; }
    public Child Child { get; set; } = null!;
}
