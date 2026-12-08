using Kalamak.Domain.Appointments;
using Kalamak.Domain.Audit;
using Kalamak.Domain.Administration;
using Kalamak.Domain.Centers;
using Kalamak.Domain.Children;
using Kalamak.Domain.Identity;
using Kalamak.Domain.Notifications;
using Kalamak.Domain.Social;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Kalamak.Infrastructure.Persistence;

public sealed class KalamakDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
{
    public KalamakDbContext(DbContextOptions<KalamakDbContext> options) : base(options) { }

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<UserPreference> UserPreferences => Set<UserPreference>();
    public DbSet<UserConsent> UserConsents => Set<UserConsent>();
    public DbSet<Center> Centers => Set<Center>();
    public DbSet<CenterUser> CenterUsers => Set<CenterUser>();
    public DbSet<Specialist> Specialists => Set<Specialist>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<SpecialistService> SpecialistServices => Set<SpecialistService>();
    public DbSet<SpecialistSchedule> SpecialistSchedules => Set<SpecialistSchedule>();
    public DbSet<SpecialistTimeOff> SpecialistTimeOffs => Set<SpecialistTimeOff>();
    public DbSet<SpecialistAvailability> SpecialistAvailabilities => Set<SpecialistAvailability>();
    public DbSet<Child> Children => Set<Child>();
    public DbSet<ChildProfile> ChildProfiles => Set<ChildProfile>();
    public DbSet<ChildGuardian> ChildGuardians => Set<ChildGuardian>();
    public DbSet<ChildEvaluation> ChildEvaluations => Set<ChildEvaluation>();
    public DbSet<TherapyGoal> TherapyGoals => Set<TherapyGoal>();
    public DbSet<TherapyProgress> TherapyProgress => Set<TherapyProgress>();
    public DbSet<SessionReport> SessionReports => Set<SessionReport>();
    public DbSet<HomeAssignment> HomeAssignments => Set<HomeAssignment>();
    public DbSet<TherapyRoom> TherapyRooms => Set<TherapyRoom>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<AppointmentStatusHistory> AppointmentStatusHistories => Set<AppointmentStatusHistory>();
    public DbSet<AppointmentReminder> AppointmentReminders => Set<AppointmentReminder>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<PostMedia> PostMedia => Set<PostMedia>();
    public DbSet<PostLike> PostLikes => Set<PostLike>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<ParentGroup> ParentGroups => Set<ParentGroup>();
    public DbSet<GroupMember> GroupMembers => Set<GroupMember>();
    public DbSet<GroupPost> GroupPosts => Set<GroupPost>();
    public DbSet<PostReport> PostReports => Set<PostReport>();
    public DbSet<CenterPost> CenterPosts => Set<CenterPost>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();
    public DbSet<DeviceToken> DeviceTokens => Set<DeviceToken>();
    public DbSet<NotificationQueueItem> NotificationQueue => Set<NotificationQueueItem>();
    public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();
    public DbSet<WhatsAppTemplate> WhatsAppTemplates => Set<WhatsAppTemplate>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SensitiveDataAccessLog> SensitiveDataAccessLogs => Set<SensitiveDataAccessLog>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(KalamakDbContext).Assembly);

        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            if (typeof(Domain.Common.BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                var method = typeof(KalamakDbContext).GetMethod(
                    nameof(SetSoftDeleteFilter),
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
                    .MakeGenericMethod(entityType.ClrType);
                method.Invoke(null, new object[] { builder });
            }
        }
    }

    private static void SetSoftDeleteFilter<TEntity>(ModelBuilder builder)
        where TEntity : Domain.Common.BaseEntity
        => builder.Entity<TEntity>().HasQueryFilter(x => !x.IsDeleted);

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = DateTimeOffset.UtcNow;
        foreach (var entry in ChangeTracker.Entries<Domain.Common.BaseEntity>())
        {
            if (entry.State == EntityState.Modified)
                entry.Entity.MarkUpdated();
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
