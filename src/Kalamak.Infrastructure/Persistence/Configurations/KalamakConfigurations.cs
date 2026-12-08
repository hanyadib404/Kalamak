using Kalamak.Domain.Appointments;
using Kalamak.Domain.Audit;
using Kalamak.Domain.Administration;
using Kalamak.Domain.Centers;
using Kalamak.Domain.Children;
using Kalamak.Domain.Identity;
using Kalamak.Domain.Notifications;
using Kalamak.Domain.Social;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kalamak.Infrastructure.Persistence.Configurations;

public sealed class CenterConfiguration : IEntityTypeConfiguration<Center>
{
    public void Configure(EntityTypeBuilder<Center> b)
    {
        b.ToTable("Centers"); b.HasKey(x => x.Id);
        b.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
        b.Property(x => x.NameEn).HasMaxLength(200).IsRequired();
        b.Property(x => x.IsPrimary).HasDefaultValue(true);
        b.HasIndex(x => new { x.NameAr, x.Status });
        b.HasIndex(x => x.IsPrimary).IsUnique().HasFilter("[IsPrimary] = 1");
    }
}

public sealed class SpecialistConfiguration : IEntityTypeConfiguration<Specialist>
{
    public void Configure(EntityTypeBuilder<Specialist> b)
    {
        b.ToTable("Specialists"); b.HasKey(x => x.Id);
        b.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        b.Property(x => x.SessionPrice).HasPrecision(18, 2);
        b.HasIndex(x => new { x.CenterId, x.IsActive });
    }
}

public sealed class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> b)
    {
        b.ToTable("Services"); b.HasKey(x => x.Id);
        b.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
        b.Property(x => x.NameEn).HasMaxLength(200).IsRequired();
        b.Property(x => x.Price).HasPrecision(18, 2);
        b.HasIndex(x => new { x.CenterId, x.IsActive });
    }
}

public sealed class ChildConfiguration : IEntityTypeConfiguration<Child>
{
    public void Configure(EntityTypeBuilder<Child> b)
    {
        b.ToTable("Children");
        b.HasKey(x => x.Id);
        b.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.PrimaryGuardianId);
        b.HasOne(x => x.PrimaryGuardian).WithMany().HasForeignKey(x => x.PrimaryGuardianId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ChildGuardianConfiguration : IEntityTypeConfiguration<ChildGuardian>
{
    public void Configure(EntityTypeBuilder<ChildGuardian> b)
    {
        b.ToTable("ChildGuardians"); b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.ChildId, x.UserId }).IsUnique();
        b.HasOne(x => x.Child).WithMany(x => x.Guardians).HasForeignKey(x => x.ChildId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> b)
    {
        b.ToTable("Appointments", t =>
        {
            t.HasCheckConstraint("CK_Appointments_Time", "[EndAtUtc] > [StartAtUtc]");
            t.HasCheckConstraint("CK_Appointments_Status", "[Status] IN (0,1,2,3,4,5,6)");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasIndex(x => new { x.SpecialistId, x.StartAtUtc, x.EndAtUtc }).HasFilter("[IsDeleted] = 0");
        b.HasIndex(x => x.IdempotencyKey).IsUnique().HasFilter("[IdempotencyKey] IS NOT NULL");
        b.HasIndex(x => x.RoomId);
        b.HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Child).WithMany().HasForeignKey(x => x.ChildId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Center).WithMany().HasForeignKey(x => x.CenterId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Specialist).WithMany().HasForeignKey(x => x.SpecialistId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Room).WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SpecialistServiceConfiguration : IEntityTypeConfiguration<SpecialistService>
{
    public void Configure(EntityTypeBuilder<SpecialistService> b)
    {
        b.ToTable("SpecialistServices"); b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.SpecialistId, x.ServiceId }).IsUnique();
        b.HasOne(x => x.Specialist).WithMany().HasForeignKey(x => x.SpecialistId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ScheduleConfiguration : IEntityTypeConfiguration<SpecialistSchedule>
{
    public void Configure(EntityTypeBuilder<SpecialistSchedule> b)
    {
        b.ToTable("SpecialistSchedules"); b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.SpecialistId, x.DayOfWeek }).IsUnique();
        b.HasOne(x => x.Specialist).WithMany().HasForeignKey(x => x.SpecialistId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PostConfiguration : IEntityTypeConfiguration<Post>
{
    public void Configure(EntityTypeBuilder<Post> b)
    {
        b.ToTable("Posts"); b.HasKey(x => x.Id);
        b.Property(x => x.Text).HasMaxLength(5000).IsRequired();
        b.Property(x => x.WhatsAppNumber).HasMaxLength(15);
        b.HasIndex(x => new { x.AuthorId, x.CreatedAt });
        b.HasIndex(x => x.Visibility);
        b.HasOne(x => x.Author).WithMany().HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Group).WithMany(x => x.Posts).HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Center).WithMany().HasForeignKey(x => x.CenterId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PostMediaConfiguration : IEntityTypeConfiguration<PostMedia>
{
    public void Configure(EntityTypeBuilder<PostMedia> b)
    {
        b.ToTable("PostMedia"); b.HasKey(x => x.Id);
        b.HasIndex(x => x.PostId);
        b.HasOne(x => x.Post).WithMany(x => x.Media).HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> b)
    {
        b.ToTable("Comments"); b.HasKey(x => x.Id);
        b.Property(x => x.Text).HasMaxLength(2000).IsRequired();
        b.HasIndex(x => new { x.PostId, x.CreatedAt });
        b.HasOne(x => x.Post).WithMany(x => x.Comments).HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Author).WithMany().HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PostLikeConfiguration : IEntityTypeConfiguration<PostLike>
{
    public void Configure(EntityTypeBuilder<PostLike> b)
    {
        b.ToTable("PostLikes"); b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.PostId, x.UserId }).IsUnique();
        b.HasOne(x => x.Post).WithMany(x => x.Likes).HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ParentGroupConfiguration : IEntityTypeConfiguration<ParentGroup>
{
    public void Configure(EntityTypeBuilder<ParentGroup> b)
    {
        b.ToTable("ParentGroups"); b.HasKey(x => x.Id);
        b.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
        b.Property(x => x.NameEn).HasMaxLength(200).IsRequired();
        b.HasIndex(x => new { x.NameAr, x.IsActive });
    }
}

public sealed class GroupMemberConfiguration : IEntityTypeConfiguration<GroupMember>
{
    public void Configure(EntityTypeBuilder<GroupMember> b)
    {
        b.ToTable("GroupMembers"); b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.GroupId, x.UserId }).IsUnique();
        b.HasOne(x => x.Group).WithMany(x => x.Members).HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class GroupPostConfiguration : IEntityTypeConfiguration<GroupPost>
{
    public void Configure(EntityTypeBuilder<GroupPost> b)
    {
        b.ToTable("GroupPosts"); b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.GroupId, x.PostId }).IsUnique();
        b.HasOne(x => x.Group).WithMany().HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Post).WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class CenterPostConfiguration : IEntityTypeConfiguration<CenterPost>
{
    public void Configure(EntityTypeBuilder<CenterPost> b)
    {
        b.ToTable("CenterPosts"); b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.CenterId, x.PostId }).IsUnique();
        b.HasOne(x => x.Post).WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PostReportConfiguration : IEntityTypeConfiguration<PostReport>
{
    public void Configure(EntityTypeBuilder<PostReport> b)
    {
        b.ToTable("PostReports"); b.HasKey(x => x.Id);
        b.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        b.HasIndex(x => new { x.PostId, x.IsResolved, x.CreatedAt });
        b.HasOne(x => x.Post).WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Reporter).WithMany().HasForeignKey(x => x.ReporterId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class NotificationQueueConfiguration : IEntityTypeConfiguration<NotificationQueueItem>
{
    public void Configure(EntityTypeBuilder<NotificationQueueItem> b)
    {
        b.ToTable("NotificationQueue"); b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.Status, x.ScheduledAtUtc });
        b.HasIndex(x => x.IdempotencyKey).IsUnique();
    }
}

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> b)
    {
        b.ToTable("RefreshTokens"); b.HasKey(x => x.Id);
        b.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasIndex(x => new { x.UserId, x.ExpiresAt });
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("AuditLogs"); b.HasKey(x => x.Id);
        b.Property(x => x.Action).HasMaxLength(200).IsRequired();
        b.Property(x => x.EntityName).HasMaxLength(200).IsRequired();
        b.HasIndex(x => new { x.EntityName, x.EntityId, x.CreatedAt });
        b.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SensitiveDataAccessLogConfiguration : IEntityTypeConfiguration<SensitiveDataAccessLog>
{
    public void Configure(EntityTypeBuilder<SensitiveDataAccessLog> b)
    {
        b.ToTable("SensitiveDataAccessLogs"); b.HasKey(x => x.Id);
        b.Property(x => x.Resource).HasMaxLength(500).IsRequired();
        b.Property(x => x.Action).HasMaxLength(100).IsRequired();
        b.HasIndex(x => new { x.ChildId, x.ActorUserId, x.CreatedAt });
        b.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> b)
    {
        b.ToTable("SystemSettings"); b.HasKey(x => x.Id);
        b.Property(x => x.Key).HasMaxLength(200).IsRequired();
        b.Property(x => x.Value).HasMaxLength(4000).IsRequired();
        b.HasIndex(x => x.Key).IsUnique();
    }
}
