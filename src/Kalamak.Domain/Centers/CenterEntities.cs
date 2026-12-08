using Kalamak.Domain.Common;
using Kalamak.Domain.Identity;

namespace Kalamak.Domain.Centers;

public sealed class Center : BaseEntity
{
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string DescriptionAr { get; set; } = string.Empty;
    public string DescriptionEn { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public CenterStatus Status { get; set; } = CenterStatus.Pending;
    public bool IsPrimary { get; set; } = true;
    public ICollection<CenterUser> CenterUsers { get; set; } = new List<CenterUser>();
    public ICollection<Service> Services { get; set; } = new List<Service>();
}

public sealed class CenterUser : BaseEntity
{
    public Guid CenterId { get; set; }
    public Guid UserId { get; set; }
    public CenterUserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public Center Center { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}

public sealed class Specialist : BaseEntity
{
    public Guid CenterId { get; set; }
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? ProfilePictureUrl { get; set; }
    public string Qualifications { get; set; } = string.Empty;
    public int ExperienceYears { get; set; }
    public string BiographyAr { get; set; } = string.Empty;
    public string BiographyEn { get; set; } = string.Empty;
    public string Specializations { get; set; } = "[]";
    public int SessionDurationMinutes { get; set; } = 45;
    public decimal SessionPrice { get; set; }
    public bool IsActive { get; set; } = true;
    public Center Center { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}

public sealed class Service : BaseEntity
{
    public Guid CenterId { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public int DurationMinutes { get; set; } = 45;
    public decimal Price { get; set; }
    public bool IsActive { get; set; } = true;
    public Center Center { get; set; } = null!;
}

public sealed class SpecialistService : BaseEntity
{
    public Guid SpecialistId { get; set; }
    public Guid ServiceId { get; set; }
    public Specialist Specialist { get; set; } = null!;
    public Service Service { get; set; } = null!;
}
