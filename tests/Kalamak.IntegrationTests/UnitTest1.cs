using Kalamak.Contracts.Children;
using Kalamak.Contracts.Appointments;
using Kalamak.Contracts.Social;
using Kalamak.Application.Social;
using Kalamak.Contracts.Progress;
using Kalamak.Domain;
using Kalamak.Domain.Appointments;
using Kalamak.Domain.Audit;
using Kalamak.Domain.Centers;
using Kalamak.Domain.Children;
using Kalamak.Domain.Identity;
using Kalamak.Domain.Social;
using Kalamak.Infrastructure.Appointments;
using Kalamak.Infrastructure.Social;
using Kalamak.Infrastructure.Progress;
using Kalamak.Infrastructure.Children;
using Kalamak.Infrastructure.Centers;
using Kalamak.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

﻿namespace Kalamak.IntegrationTests;

public class UnitTest1
{
    [Fact]
    public async Task Center_seed_creates_one_approved_branchless_center()
    {
        await using var db = CreateDb();

        var centerAdmin = new ApplicationUser
        {
            FullName = "Center Admin",
            UserName = "centeradmin",
            Email = "centeradmin@example.test"
        };
        db.Users.Add(centerAdmin);
        await db.SaveChangesAsync();

        await CenterSeeder.SeedAsync(db, [centerAdmin]);
        await CenterSeeder.SeedAsync(db, [centerAdmin]);

        var center = await db.Centers.SingleAsync();
        Assert.Equal("مركز الأنبا توماس", center.NameAr);
        Assert.Equal("Anba Thomas Center", center.NameEn);
        Assert.True(center.IsPrimary);
        Assert.Equal(CenterStatus.Approved, center.Status);
        var centerUser = await db.CenterUsers.SingleAsync();
        Assert.Equal(center.Id, centerUser.CenterId);
        Assert.Equal(centerAdmin.Id, centerUser.UserId);
        var primaryIndex = db.Model.FindEntityType(typeof(Center))!.GetIndexes()
            .Single(index => index.Properties.Count == 1 &&
                index.Properties[0].Name == nameof(Center.IsPrimary));
        Assert.True(primaryIndex.IsUnique);
        Assert.Equal("[IsPrimary] = 1", primaryIndex.GetFilter());
        Assert.Equal(true, db.Model.FindEntityType(typeof(Center))!
            .FindProperty(nameof(Center.IsPrimary))!.GetDefaultValue());
        Assert.Null(db.Model.FindEntityType(typeof(SpecialistSchedule))!.FindProperty("BranchId"));
    }

    [Fact]
    public void Sensitive_data_access_log_uses_actor_user_id_as_actor_foreign_key()
    {
        using var db = CreateDb();
        var entityType = db.Model.FindEntityType(typeof(SensitiveDataAccessLog))!;
        var actorForeignKey = entityType.GetForeignKeys()
            .Single(x => x.DependentToPrincipal?.Name == nameof(SensitiveDataAccessLog.Actor));

        Assert.Equal(nameof(SensitiveDataAccessLog.ActorUserId), Assert.Single(actorForeignKey.Properties).Name);
    }

    [Fact]
    public async Task Creating_a_child_requires_parental_consent()
    {
        await using var db = CreateDb();
        var service = new ChildService(db);
        var parentId = Guid.NewGuid();
        var request = new CreateChildRequest(
            "نور أحمد",
            new DateOnly(2020, 1, 1),
            Gender.Female,
            null,
            null,
            null,
            false);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAsync(parentId, request));
        Assert.Empty(await db.Children.ToListAsync());
    }

    [Fact]
    public async Task Parent_can_list_their_owned_children()
    {
        await using var db = CreateDb();
        var service = new ChildService(db);
        var parentId = Guid.NewGuid();
        var request = new CreateChildRequest(
            "سليم أحمد",
            new DateOnly(2019, 5, 10),
            Gender.Male,
            null,
            null,
            null,
            true);

        var child = await service.CreateAsync(parentId, request);
        var creationLog = await db.SensitiveDataAccessLogs.SingleAsync();
        Assert.Equal(parentId, creationLog.ActorUserId);
        var children = await service.GetMyChildrenAsync(parentId);

        Assert.Single(children);
        Assert.Equal(child.Id, children[0].Id);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.GetAsync(child.Id, Guid.NewGuid(), false, true));
    }

    [Fact]
    public async Task Center_admin_can_create_a_child_for_an_existing_parent_and_is_audited()
    {
        await using var db = CreateDb();
        var parent = new ApplicationUser
        {
            FullName = "Parent",
            UserName = "parent@example.test",
            Email = "parent@example.test"
        };
        var parentRole = new ApplicationRole("Parent");
        db.Users.Add(parent);
        db.Roles.Add(parentRole);
        db.UserRoles.Add(new Microsoft.AspNetCore.Identity.IdentityUserRole<Guid>
        {
            UserId = parent.Id,
            RoleId = parentRole.Id
        });
        await db.SaveChangesAsync();

        var actorId = Guid.NewGuid();
        var service = new ChildService(db);
        var child = await service.CreateForParentAsync(actorId, parent.Id, new CreateChildRequest(
            "سليم أحمد",
            new DateOnly(2019, 5, 10),
            Gender.Male,
            null,
            null,
            null,
            true));

        Assert.Equal(parent.Id, (await db.Children.SingleAsync()).PrimaryGuardianId);
        Assert.Equal(actorId, (await db.SensitiveDataAccessLogs.SingleAsync()).ActorUserId);
        Assert.Equal(child.Id, (await service.GetChildrenForParentAsync(actorId, parent.Id)).Single().Id);
        Assert.Equal(child.Id, (await service.GetMyChildrenAsync(parent.Id)).Single().Id);
    }

    [Fact]
    public async Task Specialist_sees_only_appointments_assigned_to_their_account()
    {
        await using var db = CreateDb();
        var specialistUserId = Guid.NewGuid();
        var parentId = Guid.NewGuid();
        var specialist = new Specialist
        {
            UserId = specialistUserId,
            CenterId = Guid.NewGuid(),
            FullName = "Specialist"
        };
        var child = new Kalamak.Domain.Children.Child
        {
            PrimaryGuardianId = parentId,
            FullName = "سليم أحمد"
        };
        var serviceEntity = new Service
        {
            CenterId = specialist.CenterId,
            NameAr = "جلسة تخاطب",
            NameEn = "Speech therapy"
        };
        db.Specialists.Add(specialist);
        db.Children.Add(child);
        db.Services.Add(serviceEntity);
        db.Appointments.Add(new Appointment
        {
            ParentId = parentId,
            ChildId = child.Id,
            CenterId = specialist.CenterId,
            SpecialistId = specialist.Id,
            ServiceId = serviceEntity.Id,
            StartAtUtc = DateTimeOffset.UtcNow.AddDays(1),
            EndAtUtc = DateTimeOffset.UtcNow.AddDays(1).AddHours(1),
            Status = AppointmentStatus.Pending
        });
        await db.SaveChangesAsync();

        var service = new AppointmentService(db);
        var specialistAppointments = await service.GetMyAppointmentsAsync(specialistUserId, true, 1, 20);
        var unrelatedAppointments = await service.GetMyAppointmentsAsync(Guid.NewGuid(), true, 1, 20);
        var parentAppointments = await service.GetMyAppointmentsAsync(parentId, false, 1, 20);

        Assert.Single(specialistAppointments.Items);
        Assert.Equal("سليم أحمد", specialistAppointments.Items[0].ChildName);
        Assert.Equal("جلسة تخاطب", specialistAppointments.Items[0].ServiceName);
        Assert.Empty(unrelatedAppointments.Items);
        Assert.Single(parentAppointments.Items);
    }

    [Fact]
    public async Task Specialist_can_confirm_only_an_appointment_assigned_to_them()
    {
        await using var db = CreateDb();
        var specialistUserId = Guid.NewGuid();
        var otherSpecialistUserId = Guid.NewGuid();
        var specialist = new Specialist
        {
            UserId = specialistUserId,
            CenterId = Guid.NewGuid(),
            FullName = "Assigned specialist"
        };
        var otherSpecialist = new Specialist
        {
            UserId = otherSpecialistUserId,
            CenterId = specialist.CenterId,
            FullName = "Other specialist"
        };
        var assignedAppointment = new Appointment
        {
            ParentId = Guid.NewGuid(),
            ChildId = Guid.NewGuid(),
            CenterId = specialist.CenterId,
            SpecialistId = specialist.Id,
            ServiceId = Guid.NewGuid(),
            StartAtUtc = DateTimeOffset.UtcNow.AddDays(1),
            EndAtUtc = DateTimeOffset.UtcNow.AddDays(1).AddHours(1),
            Status = AppointmentStatus.Pending
        };
        var unrelatedAppointment = new Appointment
        {
            ParentId = Guid.NewGuid(),
            ChildId = Guid.NewGuid(),
            CenterId = specialist.CenterId,
            SpecialistId = otherSpecialist.Id,
            ServiceId = Guid.NewGuid(),
            StartAtUtc = DateTimeOffset.UtcNow.AddDays(2),
            EndAtUtc = DateTimeOffset.UtcNow.AddDays(2).AddHours(1),
            Status = AppointmentStatus.Pending
        };
        db.Specialists.AddRange(specialist, otherSpecialist);
        db.Appointments.AddRange(assignedAppointment, unrelatedAppointment);
        await db.SaveChangesAsync();

        var service = new AppointmentService(db);
        var confirmed = await service.ConfirmAsync(
            assignedAppointment.Id, specialistUserId, false, new ConfirmAppointmentRequest(null));

        Assert.Equal(AppointmentStatus.Confirmed, confirmed!.Status);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ConfirmAsync(
            unrelatedAppointment.Id, specialistUserId, false, new ConfirmAppointmentRequest(null)));
    }

    [Fact]
    public async Task Cancellation_changes_status_and_invalidates_future_reminders()
    {
        await using var db = CreateDb();
        var service = new AppointmentService(db);
        var parentId = Guid.NewGuid();
        var appointment = new Appointment
        {
            ParentId = parentId,
            ChildId = Guid.NewGuid(),
            CenterId = Guid.NewGuid(),
            SpecialistId = Guid.NewGuid(),
            ServiceId = Guid.NewGuid(),
            StartAtUtc = DateTimeOffset.UtcNow.AddDays(3),
            EndAtUtc = DateTimeOffset.UtcNow.AddDays(3).AddHours(1),
            Status = AppointmentStatus.Confirmed
        };
        db.Appointments.Add(appointment);
        db.AppointmentReminders.AddRange(
            new AppointmentReminder
            {
                AppointmentId = appointment.Id,
                Type = ReminderType.AppointmentDay,
                ScheduledAtUtc = DateTimeOffset.UtcNow.AddDays(2)
            },
            new AppointmentReminder
            {
                AppointmentId = appointment.Id,
                Type = ReminderType.BeforeStart,
                ScheduledAtUtc = DateTimeOffset.UtcNow.AddDays(2).AddHours(23)
            });
        await db.SaveChangesAsync();

        var result = await service.CancelAsync(
            appointment.Id,
            parentId,
            false,
            new CancelAppointmentRequest("Parent requested cancellation"));

        Assert.NotNull(result);
        Assert.Equal(AppointmentStatus.CancelledByParent, result.Status);
        Assert.All(
            db.AppointmentReminders.Where(x => x.AppointmentId == appointment.Id),
            reminder => Assert.True(reminder.IsCancelled));
    }

    [Fact]
    public async Task Idempotent_request_returns_existing_appointment()
    {
        await using var db = CreateDb();
        var service = new AppointmentService(db);
        var parentId = Guid.NewGuid();
        var childId = Guid.NewGuid();
        var key = Guid.NewGuid();
        var start = DateTimeOffset.UtcNow.AddDays(5);
        var existing = new Appointment
        {
            ParentId = parentId,
            ChildId = childId,
            CenterId = Guid.NewGuid(),
            SpecialistId = Guid.NewGuid(),
            ServiceId = Guid.NewGuid(),
            IdempotencyKey = key,
            StartAtUtc = start,
            EndAtUtc = start.AddHours(1),
            Status = AppointmentStatus.Pending
        };
        db.Appointments.Add(existing);
        await db.SaveChangesAsync();

        db.ChildGuardians.Add(new ChildGuardian
        {
            ChildId = childId,
            UserId = parentId,
            Relation = GuardianRelation.Parent,
            CanBookAppointments = true,
            CanViewReports = true
        });
        await db.SaveChangesAsync();

        var result = await service.CreateAsync(parentId, new CreateAppointmentRequest(
            existing.SpecialistId,
            existing.ServiceId,
            childId,
            null,
            start,
            key,
            null));

        Assert.Equal(existing.Id, result.Id);
        Assert.Single(db.Appointments.Where(x => x.IdempotencyKey == key));
    }

    [Fact]
    public async Task Post_author_can_edit_but_other_parent_cannot()
    {
        await using var db = CreateDb();
        var service = new SocialService(db, new TestPostImageStorage());
        var authorId = Guid.NewGuid();
        var post = new Post { AuthorId = authorId, Text = "تجربة مجتمع كلامك" };
        db.Posts.Add(post);
        await db.SaveChangesAsync();

        var updated = await service.UpdatePostAsync(
            post.Id, authorId, new UpdatePostRequest("تم تعديل المنشور"));
        Assert.NotNull(updated);
        Assert.Equal("تم تعديل المنشور", updated.Text);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.UpdatePostAsync(post.Id, Guid.NewGuid(),
                new UpdatePostRequest("تعديل غير مسموح")));
    }

    [Fact]
    public async Task Center_admin_post_includes_whatsapp_number_and_uploaded_image()
    {
        await using var db = CreateDb();
        var service = new SocialService(db, new TestPostImageStorage());

        var post = await service.CreateCenterAdminPostAsync(
            Guid.NewGuid(),
            new CreateCenterAdminPostRequest("إعلان المركز", "+20 1234-567-890"),
            [1, 2, 3],
            "image/png");

        Assert.Equal("201234567890", post.WhatsAppNumber);
        Assert.Equal("/api/v1/uploads/posts/test-image.png", Assert.Single(post.Media).Url);
        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateCenterAdminPostAsync(
            Guid.NewGuid(),
            new CreateCenterAdminPostRequest("رقم غير صالح", "contact 201234567890"),
            null,
            null));
    }

    [Fact]
    public async Task Anonymous_feed_shows_public_center_posts_only()
    {
        await using var db = CreateDb();
        var service = new SocialService(db, new TestPostImageStorage());
        var centerPost = await service.CreateCenterAdminPostAsync(
            Guid.NewGuid(), new CreateCenterAdminPostRequest("إعلان عام", "+201234567890"), null, null);
        var parentsOnly = new Post { AuthorId = Guid.NewGuid(), Text = "لأولياء الأمور", Visibility = PostVisibility.Parents, IsApproved = true };
        db.Posts.Add(parentsOnly);
        await db.SaveChangesAsync();

        var anonymousFeed = await service.GetFeedAsync(null, null, null, 1, 20);
        var signedInFeed = await service.GetFeedAsync(Guid.NewGuid(), null, null, 1, 20);

        Assert.Equal(centerPost.Id, Assert.Single(anonymousFeed).Id);
        Assert.Equal(2, signedInFeed.Count);
        Assert.Null(await service.GetPostAsync(parentsOnly.Id, null));
        Assert.NotNull(await service.GetPostAsync(parentsOnly.Id, Guid.NewGuid()));
    }

    [Fact]
    public async Task Parent_can_like_comment_and_report_post()
    {
        await using var db = CreateDb();
        var service = new SocialService(db, new TestPostImageStorage());
        var authorId = Guid.NewGuid();
        var readerId = Guid.NewGuid();
        var post = new Post { AuthorId = authorId, Text = "منشور للتفاعل" };
        db.Posts.Add(post);
        await db.SaveChangesAsync();

        Assert.True(await service.ToggleLikeAsync(post.Id, readerId));
        Assert.False(await service.ToggleLikeAsync(post.Id, readerId));

        var comment = await service.CreateCommentAsync(post.Id, readerId,
            new CreateCommentRequest("تعليق مسموح"));
        Assert.Equal("تعليق مسموح", comment.Text);

        var reportId = await service.ReportPostAsync(post.Id, readerId,
            new ReportPostRequest("محتوى غير مناسب"));
        Assert.NotEqual(Guid.Empty, reportId);
    }

    [Fact]
    public async Task Specialist_cannot_create_clinical_record_for_unassigned_child()
    {
        await using var db = CreateDb();
        var service = new ProgressService(db);
        var specialistUserId = Guid.NewGuid();
        var childId = Guid.NewGuid();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.CreateGoalAsync(
                childId,
                specialistUserId,
                new CreateGoalRequest("هدف النطق", "تدريب الأصوات", null)));
    }

    [Fact]
    public async Task Specialist_evaluation_and_report_are_visible_to_parent_without_private_notes()
    {
        await using var db = CreateDb();
        var specialistUserId = Guid.NewGuid();
        var parentId = Guid.NewGuid();
        var specialist = new Specialist { UserId = specialistUserId, CenterId = Guid.NewGuid(), FullName = "د. مريم", IsActive = true };
        var child = new Kalamak.Domain.Children.Child { PrimaryGuardianId = parentId, FullName = "يوسف" };
        var serviceEntity = new Service { CenterId = specialist.CenterId, NameAr = "جلسة تخاطب", NameEn = "Speech therapy" };
        var appointment = new Appointment
        {
            ParentId = parentId,
            ChildId = child.Id,
            CenterId = specialist.CenterId,
            SpecialistId = specialist.Id,
            ServiceId = serviceEntity.Id,
            StartAtUtc = DateTimeOffset.UtcNow.AddHours(-2),
            EndAtUtc = DateTimeOffset.UtcNow.AddHours(-1),
            Status = AppointmentStatus.Completed
        };
        db.Specialists.Add(specialist);
        db.Children.Add(child);
        db.ChildGuardians.Add(new ChildGuardian { ChildId = child.Id, UserId = parentId, CanViewReports = true });
        db.Services.Add(serviceEntity);
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();
        var service = new ProgressService(db);

        await service.CreateEvaluationAsync(child.Id, specialistUserId,
            new CreateEvaluationRequest("تحسن واضح في نطق الحروف", "{\"areas\":[{\"key\":\"articulation\",\"score\":4}]}"));
        await service.CreateReportAsync(child.Id, specialistUserId,
            new CreateSessionReportRequest(appointment.Id, "تدريب على حرف الراء", "ملاحظة داخلية", null));

        var evaluations = await service.GetEvaluationsAsync(child.Id, parentId, false, false);
        var parentReports = await service.GetReportsAsync(child.Id, parentId, false, false);
        var specialistReports = await service.GetReportsAsync(child.Id, specialistUserId, false, true);

        Assert.Equal("د. مريم", Assert.Single(evaluations).SpecialistName);
        var parentReport = Assert.Single(parentReports);
        Assert.Null(parentReport.PrivateNotes);
        Assert.Equal("جلسة تخاطب", parentReport.ServiceName);
        Assert.Equal(appointment.StartAtUtc, parentReport.SessionStartAtUtc);
        Assert.Equal("ملاحظة داخلية", Assert.Single(specialistReports).PrivateNotes);

        var duplicate = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateReportAsync(child.Id, specialistUserId,
                new CreateSessionReportRequest(appointment.Id, "تقرير مكرر", null, null)));
        Assert.Equal("SESSION_REPORT_EXISTS", duplicate.Message);
    }

    [Fact]
    public async Task Goal_owner_marks_it_achieved_and_parent_completes_assignment()
    {
        await using var db = CreateDb();
        var specialistUserId = Guid.NewGuid();
        var otherSpecialistUserId = Guid.NewGuid();
        var parentId = Guid.NewGuid();
        var specialist = new Specialist { UserId = specialistUserId, CenterId = Guid.NewGuid(), FullName = "د. مريم", IsActive = true };
        var other = new Specialist { UserId = otherSpecialistUserId, CenterId = specialist.CenterId, FullName = "د. مينا", IsActive = true };
        var child = new Kalamak.Domain.Children.Child { PrimaryGuardianId = parentId, FullName = "يوسف" };
        var serviceEntity = new Service { CenterId = specialist.CenterId, NameAr = "جلسة تخاطب", NameEn = "Speech therapy" };
        db.Specialists.AddRange(specialist, other);
        db.Children.Add(child);
        db.ChildGuardians.Add(new ChildGuardian { ChildId = child.Id, UserId = parentId, CanViewReports = true });
        db.Services.Add(serviceEntity);
        db.Appointments.Add(new Appointment
        {
            ParentId = parentId, ChildId = child.Id, CenterId = specialist.CenterId,
            SpecialistId = specialist.Id, ServiceId = serviceEntity.Id,
            StartAtUtc = DateTimeOffset.UtcNow.AddDays(1), EndAtUtc = DateTimeOffset.UtcNow.AddDays(1).AddHours(1),
            Status = AppointmentStatus.Confirmed
        });
        await db.SaveChangesAsync();
        var service = new ProgressService(db);

        var goal = await service.CreateGoalAsync(child.Id, specialistUserId, new CreateGoalRequest("نطق حرف الراء", "في بداية الكلمة", null));
        var assignment = await service.CreateAssignmentAsync(child.Id, specialistUserId, new CreateAssignmentRequest("قراءة قصة", "١٠ دقائق يوميًا", null));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpdateGoalAsync(
            goal.Id, otherSpecialistUserId, new UpdateGoalRequest(goal.Title, goal.Description, null, true)));
        var achieved = await service.UpdateGoalAsync(
            goal.Id, specialistUserId, new UpdateGoalRequest(goal.Title, goal.Description, null, true));
        var done = await service.CompleteAssignmentAsync(assignment.Id, parentId, new CompleteAssignmentRequest(true));

        Assert.True(achieved!.IsCompleted);
        Assert.True(done!.IsCompleted);
        var parentGoals = await service.GetGoalsAsync(child.Id, parentId, false, false);
        var parentAssignments = await service.GetAssignmentsAsync(child.Id, parentId, false, false);
        Assert.Equal("د. مريم", Assert.Single(parentGoals).SpecialistName);
        Assert.True(Assert.Single(parentAssignments).IsCompleted);
    }

    [Fact]
    public async Task Center_calendar_lists_every_family_in_window_with_parent_names()
    {
        await using var db = CreateDb();
        var specialist = new Specialist { UserId = Guid.NewGuid(), CenterId = Guid.NewGuid(), FullName = "د. مريم", IsActive = true };
        var serviceEntity = new Service { CenterId = specialist.CenterId, NameAr = "جلسة تخاطب", NameEn = "Speech" };
        var parentA = new ApplicationUser { Id = Guid.NewGuid(), UserName = "a@x.test", FullName = "منى أحمد" };
        var parentB = new ApplicationUser { Id = Guid.NewGuid(), UserName = "b@x.test", FullName = "سامح فؤاد" };
        var childA = new Kalamak.Domain.Children.Child { PrimaryGuardianId = parentA.Id, FullName = "يوسف" };
        var childB = new Kalamak.Domain.Children.Child { PrimaryGuardianId = parentB.Id, FullName = "سارة" };
        db.Users.AddRange(parentA, parentB);
        db.Specialists.Add(specialist);
        db.Services.Add(serviceEntity);
        db.Children.AddRange(childA, childB);
        var monday = new DateTimeOffset(2027, 1, 4, 9, 0, 0, TimeSpan.Zero);
        Appointment Make(ApplicationUser p, Kalamak.Domain.Children.Child c, DateTimeOffset start) => new()
        {
            ParentId = p.Id, ChildId = c.Id, CenterId = specialist.CenterId, SpecialistId = specialist.Id,
            ServiceId = serviceEntity.Id, StartAtUtc = start, EndAtUtc = start.AddHours(1), Status = AppointmentStatus.Confirmed
        };
        db.Appointments.AddRange(
            Make(parentA, childA, monday),
            Make(parentB, childB, monday.AddDays(1)),
            Make(parentB, childB, monday.AddDays(10)));   // outside the week
        await db.SaveChangesAsync();

        var result = await new AppointmentService(db).GetCenterAppointmentsAsync(
            1, 100, monday.AddDays(-1), monday.AddDays(6));

        Assert.Equal(2, result.TotalCount);
        Assert.Equal(new[] { "منى أحمد", "سامح فؤاد" }, result.Items.Select(x => x.ParentName));
        Assert.Equal(new[] { "يوسف", "سارة" }, result.Items.Select(x => x.ChildName));
    }

    private static KalamakDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<KalamakDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new KalamakDbContext(options);
    }

    private sealed class TestPostImageStorage : IPostImageStorage
    {
        public Task<string> SaveAsync(
            byte[] content, string contentType, CancellationToken cancellationToken = default)
            => Task.FromResult("/api/v1/uploads/posts/test-image.png");

        public Task DeleteAsync(
            string storageKey, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

}
