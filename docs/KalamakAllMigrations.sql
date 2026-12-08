IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] uniqueidentifier NOT NULL,
        [FullName] nvarchar(max) NOT NULL,
        [PreferredLanguage] nvarchar(max) NOT NULL,
        [TimeZone] nvarchar(max) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [Centers] (
        [Id] uniqueidentifier NOT NULL,
        [NameAr] nvarchar(200) NOT NULL,
        [NameEn] nvarchar(200) NOT NULL,
        [DescriptionAr] nvarchar(max) NOT NULL,
        [DescriptionEn] nvarchar(max) NOT NULL,
        [LogoUrl] nvarchar(max) NULL,
        [Phone] nvarchar(max) NULL,
        [Email] nvarchar(max) NULL,
        [Address] nvarchar(max) NULL,
        [Status] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Centers] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [ParentGroups] (
        [Id] uniqueidentifier NOT NULL,
        [NameAr] nvarchar(max) NOT NULL,
        [NameEn] nvarchar(max) NOT NULL,
        [DescriptionAr] nvarchar(max) NOT NULL,
        [DescriptionEn] nvarchar(max) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_ParentGroups] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [WhatsAppTemplates] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [LanguageCode] nvarchar(max) NOT NULL,
        [ProviderTemplateName] nvarchar(max) NOT NULL,
        [TemplateVersion] nvarchar(max) NOT NULL,
        [IsApproved] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_WhatsAppTemplates] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] uniqueidentifier NOT NULL,
        [RoleId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] uniqueidentifier NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] uniqueidentifier NOT NULL,
        [ActorUserId] uniqueidentifier NULL,
        [Action] nvarchar(200) NOT NULL,
        [EntityName] nvarchar(200) NOT NULL,
        [EntityId] nvarchar(450) NULL,
        [OldValuesJson] nvarchar(max) NULL,
        [NewValuesJson] nvarchar(max) NULL,
        [IpAddress] nvarchar(max) NULL,
        [ActorId] uniqueidentifier NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AuditLogs_AspNetUsers_ActorId] FOREIGN KEY ([ActorId]) REFERENCES [AspNetUsers] ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [Children] (
        [Id] uniqueidentifier NOT NULL,
        [PrimaryGuardianId] uniqueidentifier NOT NULL,
        [FullName] nvarchar(200) NOT NULL,
        [DateOfBirth] date NOT NULL,
        [Gender] int NOT NULL,
        [ProfilePictureUrl] nvarchar(max) NULL,
        [ParentNotes] nvarchar(max) NULL,
        [MedicalHistory] nvarchar(max) NULL,
        [ConsentCaptured] bit NOT NULL,
        [ConsentCapturedAt] datetimeoffset NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Children] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Children_Consent] CHECK ([ConsentCaptured] = 1),
        CONSTRAINT [FK_Children_AspNetUsers_PrimaryGuardianId] FOREIGN KEY ([PrimaryGuardianId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [DeviceTokens] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Token] nvarchar(max) NOT NULL,
        [Platform] nvarchar(max) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_DeviceTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DeviceTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [NotificationPreferences] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Channel] int NOT NULL,
        [IsEnabled] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_NotificationPreferences] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_NotificationPreferences_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [NotificationQueue] (
        [Id] uniqueidentifier NOT NULL,
        [AppointmentId] uniqueidentifier NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Channel] int NOT NULL,
        [EventType] nvarchar(max) NOT NULL,
        [PayloadJson] nvarchar(max) NOT NULL,
        [Status] int NOT NULL,
        [ScheduledAtUtc] datetimeoffset NOT NULL,
        [ProcessedAtUtc] datetimeoffset NULL,
        [AttemptCount] int NOT NULL,
        [MaxAttempts] int NOT NULL,
        [LastError] nvarchar(max) NULL,
        [ProviderMessageId] nvarchar(max) NULL,
        [IdempotencyKey] nvarchar(450) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_NotificationQueue] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_NotificationQueue_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [Notifications] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [TitleAr] nvarchar(max) NOT NULL,
        [TitleEn] nvarchar(max) NOT NULL,
        [BodyAr] nvarchar(max) NOT NULL,
        [BodyEn] nvarchar(max) NOT NULL,
        [ActionUrl] nvarchar(max) NULL,
        [IsRead] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Notifications_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [RefreshTokens] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [TokenHash] nvarchar(max) NOT NULL,
        [ExpiresAt] datetimeoffset NOT NULL,
        [RevokedAt] datetimeoffset NULL,
        [ReplacedByTokenHash] nvarchar(max) NULL,
        [CreatedByIp] nvarchar(max) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RefreshTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [SensitiveDataAccessLogs] (
        [Id] uniqueidentifier NOT NULL,
        [ActorUserId] uniqueidentifier NOT NULL,
        [ChildId] uniqueidentifier NULL,
        [Resource] nvarchar(500) NOT NULL,
        [Action] nvarchar(100) NOT NULL,
        [IpAddress] nvarchar(max) NULL,
        [ActorId] uniqueidentifier NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_SensitiveDataAccessLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SensitiveDataAccessLogs_AspNetUsers_ActorId] FOREIGN KEY ([ActorId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [UserConsents] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [ConsentType] nvarchar(max) NOT NULL,
        [Version] nvarchar(max) NOT NULL,
        [Accepted] bit NOT NULL,
        [AcceptedAt] datetimeoffset NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_UserConsents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserConsents_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [UserPreferences] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Language] nvarchar(max) NOT NULL,
        [TimeZone] nvarchar(max) NOT NULL,
        [WhatsAppOptIn] bit NOT NULL,
        [PushOptIn] bit NOT NULL,
        [InAppOptIn] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_UserPreferences] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserPreferences_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [CenterBranches] (
        [Id] uniqueidentifier NOT NULL,
        [CenterId] uniqueidentifier NOT NULL,
        [NameAr] nvarchar(200) NOT NULL,
        [NameEn] nvarchar(max) NOT NULL,
        [Address] nvarchar(max) NOT NULL,
        [City] nvarchar(100) NOT NULL,
        [Latitude] decimal(9,6) NULL,
        [Longitude] decimal(9,6) NULL,
        [Phone] nvarchar(max) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_CenterBranches] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CenterBranches_Centers_CenterId] FOREIGN KEY ([CenterId]) REFERENCES [Centers] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [CenterUsers] (
        [Id] uniqueidentifier NOT NULL,
        [CenterId] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Role] int NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_CenterUsers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CenterUsers_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_CenterUsers_Centers_CenterId] FOREIGN KEY ([CenterId]) REFERENCES [Centers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [Services] (
        [Id] uniqueidentifier NOT NULL,
        [CenterId] uniqueidentifier NOT NULL,
        [NameAr] nvarchar(200) NOT NULL,
        [NameEn] nvarchar(200) NOT NULL,
        [DurationMinutes] int NOT NULL,
        [Price] decimal(18,2) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Services] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Services_Centers_CenterId] FOREIGN KEY ([CenterId]) REFERENCES [Centers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [Specialists] (
        [Id] uniqueidentifier NOT NULL,
        [CenterId] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [FullName] nvarchar(200) NOT NULL,
        [ProfilePictureUrl] nvarchar(max) NULL,
        [Qualifications] nvarchar(max) NOT NULL,
        [ExperienceYears] int NOT NULL,
        [BiographyAr] nvarchar(max) NOT NULL,
        [BiographyEn] nvarchar(max) NOT NULL,
        [Specializations] nvarchar(max) NOT NULL,
        [SessionDurationMinutes] int NOT NULL,
        [SessionPrice] decimal(18,2) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Specialists] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Specialists_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Specialists_Centers_CenterId] FOREIGN KEY ([CenterId]) REFERENCES [Centers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [GroupMembers] (
        [Id] uniqueidentifier NOT NULL,
        [GroupId] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [IsModerator] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_GroupMembers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GroupMembers_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GroupMembers_ParentGroups_GroupId] FOREIGN KEY ([GroupId]) REFERENCES [ParentGroups] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [Posts] (
        [Id] uniqueidentifier NOT NULL,
        [AuthorId] uniqueidentifier NOT NULL,
        [GroupId] uniqueidentifier NULL,
        [CenterId] uniqueidentifier NULL,
        [Text] nvarchar(max) NOT NULL,
        [Visibility] int NOT NULL,
        [IsApproved] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Posts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Posts_AspNetUsers_AuthorId] FOREIGN KEY ([AuthorId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Posts_Centers_CenterId] FOREIGN KEY ([CenterId]) REFERENCES [Centers] ([Id]),
        CONSTRAINT [FK_Posts_ParentGroups_GroupId] FOREIGN KEY ([GroupId]) REFERENCES [ParentGroups] ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [ChildEvaluations] (
        [Id] uniqueidentifier NOT NULL,
        [ChildId] uniqueidentifier NOT NULL,
        [SpecialistId] uniqueidentifier NOT NULL,
        [Summary] nvarchar(max) NOT NULL,
        [FindingsJson] nvarchar(max) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_ChildEvaluations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ChildEvaluations_Children_ChildId] FOREIGN KEY ([ChildId]) REFERENCES [Children] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [ChildGuardians] (
        [Id] uniqueidentifier NOT NULL,
        [ChildId] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Relation] int NOT NULL,
        [CanBookAppointments] bit NOT NULL,
        [CanViewReports] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_ChildGuardians] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ChildGuardians_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ChildGuardians_Children_ChildId] FOREIGN KEY ([ChildId]) REFERENCES [Children] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [ChildProfiles] (
        [Id] uniqueidentifier NOT NULL,
        [ChildId] uniqueidentifier NOT NULL,
        [PreferredLanguage] nvarchar(max) NOT NULL,
        [DevelopmentNotes] nvarchar(max) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_ChildProfiles] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ChildProfiles_Children_ChildId] FOREIGN KEY ([ChildId]) REFERENCES [Children] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [HomeAssignments] (
        [Id] uniqueidentifier NOT NULL,
        [ChildId] uniqueidentifier NOT NULL,
        [SpecialistId] uniqueidentifier NOT NULL,
        [Title] nvarchar(max) NOT NULL,
        [Instructions] nvarchar(max) NOT NULL,
        [DueDate] date NULL,
        [IsCompleted] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_HomeAssignments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_HomeAssignments_Children_ChildId] FOREIGN KEY ([ChildId]) REFERENCES [Children] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [SessionReports] (
        [Id] uniqueidentifier NOT NULL,
        [ChildId] uniqueidentifier NOT NULL,
        [SpecialistId] uniqueidentifier NOT NULL,
        [AppointmentId] uniqueidentifier NOT NULL,
        [Summary] nvarchar(max) NOT NULL,
        [PrivateNotes] nvarchar(max) NULL,
        [AttachmentUrl] nvarchar(max) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_SessionReports] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SessionReports_Children_ChildId] FOREIGN KEY ([ChildId]) REFERENCES [Children] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [TherapyGoals] (
        [Id] uniqueidentifier NOT NULL,
        [ChildId] uniqueidentifier NOT NULL,
        [SpecialistId] uniqueidentifier NOT NULL,
        [Title] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [TargetDate] date NULL,
        [IsCompleted] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_TherapyGoals] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TherapyGoals_Children_ChildId] FOREIGN KEY ([ChildId]) REFERENCES [Children] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [TherapyProgress] (
        [Id] uniqueidentifier NOT NULL,
        [ChildId] uniqueidentifier NOT NULL,
        [SpecialistId] uniqueidentifier NOT NULL,
        [AppointmentId] uniqueidentifier NULL,
        [Score] int NOT NULL,
        [Notes] nvarchar(max) NOT NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_TherapyProgress] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TherapyProgress_Children_ChildId] FOREIGN KEY ([ChildId]) REFERENCES [Children] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [NotificationLogs] (
        [Id] uniqueidentifier NOT NULL,
        [QueueItemId] uniqueidentifier NOT NULL,
        [Channel] int NOT NULL,
        [Status] int NOT NULL,
        [ProviderMessageId] nvarchar(max) NULL,
        [Error] nvarchar(max) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_NotificationLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_NotificationLogs_NotificationQueue_QueueItemId] FOREIGN KEY ([QueueItemId]) REFERENCES [NotificationQueue] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [TherapyRooms] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_TherapyRooms] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TherapyRooms_CenterBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [CenterBranches] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [SpecialistAvailabilities] (
        [Id] uniqueidentifier NOT NULL,
        [SpecialistId] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [StartAtUtc] datetimeoffset NOT NULL,
        [EndAtUtc] datetimeoffset NOT NULL,
        [IsAvailable] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_SpecialistAvailabilities] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SpecialistAvailabilities_CenterBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [CenterBranches] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_SpecialistAvailabilities_Specialists_SpecialistId] FOREIGN KEY ([SpecialistId]) REFERENCES [Specialists] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [SpecialistBranches] (
        [Id] uniqueidentifier NOT NULL,
        [SpecialistId] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_SpecialistBranches] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SpecialistBranches_CenterBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [CenterBranches] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_SpecialistBranches_Specialists_SpecialistId] FOREIGN KEY ([SpecialistId]) REFERENCES [Specialists] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [SpecialistSchedules] (
        [Id] uniqueidentifier NOT NULL,
        [SpecialistId] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [DayOfWeek] tinyint NOT NULL,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [BufferMinutes] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_SpecialistSchedules] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SpecialistSchedules_CenterBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [CenterBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SpecialistSchedules_Specialists_SpecialistId] FOREIGN KEY ([SpecialistId]) REFERENCES [Specialists] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [SpecialistTimeOffs] (
        [Id] uniqueidentifier NOT NULL,
        [SpecialistId] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [StartAtUtc] datetimeoffset NOT NULL,
        [EndAtUtc] datetimeoffset NOT NULL,
        [Reason] nvarchar(max) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_SpecialistTimeOffs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SpecialistTimeOffs_Specialists_SpecialistId] FOREIGN KEY ([SpecialistId]) REFERENCES [Specialists] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [CenterPosts] (
        [Id] uniqueidentifier NOT NULL,
        [CenterId] uniqueidentifier NOT NULL,
        [PostId] uniqueidentifier NOT NULL,
        [IsOfficial] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_CenterPosts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CenterPosts_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [Comments] (
        [Id] uniqueidentifier NOT NULL,
        [PostId] uniqueidentifier NOT NULL,
        [AuthorId] uniqueidentifier NOT NULL,
        [ParentCommentId] uniqueidentifier NULL,
        [Text] nvarchar(2000) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Comments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Comments_AspNetUsers_AuthorId] FOREIGN KEY ([AuthorId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Comments_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [GroupPosts] (
        [Id] uniqueidentifier NOT NULL,
        [GroupId] uniqueidentifier NOT NULL,
        [PostId] uniqueidentifier NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_GroupPosts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GroupPosts_ParentGroups_GroupId] FOREIGN KEY ([GroupId]) REFERENCES [ParentGroups] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GroupPosts_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [PostLikes] (
        [Id] uniqueidentifier NOT NULL,
        [PostId] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_PostLikes] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PostLikes_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PostLikes_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [PostMedia] (
        [Id] uniqueidentifier NOT NULL,
        [PostId] uniqueidentifier NOT NULL,
        [StorageKey] nvarchar(max) NOT NULL,
        [MediaType] nvarchar(max) NOT NULL,
        [FileName] nvarchar(max) NULL,
        [FileSizeBytes] bigint NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_PostMedia] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PostMedia_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [PostReports] (
        [Id] uniqueidentifier NOT NULL,
        [PostId] uniqueidentifier NOT NULL,
        [ReporterId] uniqueidentifier NOT NULL,
        [Reason] nvarchar(max) NOT NULL,
        [IsResolved] bit NOT NULL,
        [ReviewedByUserId] uniqueidentifier NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_PostReports] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PostReports_AspNetUsers_ReporterId] FOREIGN KEY ([ReporterId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PostReports_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [Appointments] (
        [Id] uniqueidentifier NOT NULL,
        [ParentId] uniqueidentifier NOT NULL,
        [ChildId] uniqueidentifier NOT NULL,
        [CenterId] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [SpecialistId] uniqueidentifier NOT NULL,
        [ServiceId] uniqueidentifier NOT NULL,
        [RoomId] uniqueidentifier NULL,
        [IdempotencyKey] uniqueidentifier NULL,
        [StartAtUtc] datetimeoffset NOT NULL,
        [EndAtUtc] datetimeoffset NOT NULL,
        [Status] int NOT NULL,
        [ParentNotes] nvarchar(max) NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Appointments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Appointments_Status] CHECK ([Status] IN (0,1,2,3,4,5,6)),
        CONSTRAINT [CK_Appointments_Time] CHECK ([EndAtUtc] > [StartAtUtc]),
        CONSTRAINT [FK_Appointments_AspNetUsers_ParentId] FOREIGN KEY ([ParentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Appointments_CenterBranches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [CenterBranches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Appointments_Centers_CenterId] FOREIGN KEY ([CenterId]) REFERENCES [Centers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Appointments_Children_ChildId] FOREIGN KEY ([ChildId]) REFERENCES [Children] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Appointments_Services_ServiceId] FOREIGN KEY ([ServiceId]) REFERENCES [Services] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Appointments_Specialists_SpecialistId] FOREIGN KEY ([SpecialistId]) REFERENCES [Specialists] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Appointments_TherapyRooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [TherapyRooms] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [AppointmentReminders] (
        [Id] uniqueidentifier NOT NULL,
        [AppointmentId] uniqueidentifier NOT NULL,
        [Type] int NOT NULL,
        [ScheduledAtUtc] datetimeoffset NOT NULL,
        [SentAtUtc] datetimeoffset NULL,
        [IsCancelled] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_AppointmentReminders] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AppointmentReminders_Appointments_AppointmentId] FOREIGN KEY ([AppointmentId]) REFERENCES [Appointments] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE TABLE [AppointmentStatusHistories] (
        [Id] uniqueidentifier NOT NULL,
        [AppointmentId] uniqueidentifier NOT NULL,
        [FromStatus] int NOT NULL,
        [ToStatus] int NOT NULL,
        [ChangedByUserId] uniqueidentifier NULL,
        [Reason] nvarchar(max) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_AppointmentStatusHistories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AppointmentStatusHistories_Appointments_AppointmentId] FOREIGN KEY ([AppointmentId]) REFERENCES [Appointments] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_AppointmentReminders_AppointmentId] ON [AppointmentReminders] ([AppointmentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Appointments_BranchId] ON [Appointments] ([BranchId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Appointments_CenterId] ON [Appointments] ([CenterId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Appointments_ChildId] ON [Appointments] ([ChildId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Appointments_IdempotencyKey] ON [Appointments] ([IdempotencyKey]) WHERE [IdempotencyKey] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Appointments_ParentId] ON [Appointments] ([ParentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Appointments_RoomId] ON [Appointments] ([RoomId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Appointments_ServiceId] ON [Appointments] ([ServiceId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_Appointments_SpecialistId_StartAtUtc_EndAtUtc] ON [Appointments] ([SpecialistId], [StartAtUtc], [EndAtUtc]) WHERE [IsDeleted] = 0');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_AppointmentStatusHistories_AppointmentId] ON [AppointmentStatusHistories] ([AppointmentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_ActorId] ON [AuditLogs] ([ActorId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_EntityName_EntityId_CreatedAt] ON [AuditLogs] ([EntityName], [EntityId], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_CenterBranches_CenterId_City] ON [CenterBranches] ([CenterId], [City]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_CenterPosts_PostId] ON [CenterPosts] ([PostId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Centers_NameAr_Status] ON [Centers] ([NameAr], [Status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_CenterUsers_CenterId] ON [CenterUsers] ([CenterId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_CenterUsers_UserId] ON [CenterUsers] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_ChildEvaluations_ChildId] ON [ChildEvaluations] ([ChildId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ChildGuardians_ChildId_UserId] ON [ChildGuardians] ([ChildId], [UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_ChildGuardians_UserId] ON [ChildGuardians] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_ChildProfiles_ChildId] ON [ChildProfiles] ([ChildId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Children_PrimaryGuardianId] ON [Children] ([PrimaryGuardianId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Comments_AuthorId] ON [Comments] ([AuthorId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Comments_PostId_CreatedAt] ON [Comments] ([PostId], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_DeviceTokens_UserId] ON [DeviceTokens] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_GroupMembers_GroupId] ON [GroupMembers] ([GroupId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_GroupMembers_UserId] ON [GroupMembers] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_GroupPosts_GroupId] ON [GroupPosts] ([GroupId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_GroupPosts_PostId] ON [GroupPosts] ([PostId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_HomeAssignments_ChildId] ON [HomeAssignments] ([ChildId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_NotificationLogs_QueueItemId] ON [NotificationLogs] ([QueueItemId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_NotificationPreferences_UserId] ON [NotificationPreferences] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_NotificationQueue_IdempotencyKey] ON [NotificationQueue] ([IdempotencyKey]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_NotificationQueue_Status_ScheduledAtUtc] ON [NotificationQueue] ([Status], [ScheduledAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_NotificationQueue_UserId] ON [NotificationQueue] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Notifications_UserId] ON [Notifications] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_PostLikes_PostId] ON [PostLikes] ([PostId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_PostLikes_UserId] ON [PostLikes] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_PostMedia_PostId] ON [PostMedia] ([PostId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_PostReports_PostId] ON [PostReports] ([PostId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_PostReports_ReporterId] ON [PostReports] ([ReporterId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Posts_AuthorId_CreatedAt] ON [Posts] ([AuthorId], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Posts_CenterId] ON [Posts] ([CenterId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Posts_GroupId] ON [Posts] ([GroupId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Posts_Visibility] ON [Posts] ([Visibility]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_UserId] ON [RefreshTokens] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_SensitiveDataAccessLogs_ActorId] ON [SensitiveDataAccessLogs] ([ActorId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_SensitiveDataAccessLogs_ChildId_ActorUserId_CreatedAt] ON [SensitiveDataAccessLogs] ([ChildId], [ActorUserId], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Services_CenterId_IsActive] ON [Services] ([CenterId], [IsActive]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_SessionReports_ChildId] ON [SessionReports] ([ChildId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_SpecialistAvailabilities_BranchId] ON [SpecialistAvailabilities] ([BranchId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_SpecialistAvailabilities_SpecialistId] ON [SpecialistAvailabilities] ([SpecialistId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_SpecialistBranches_BranchId] ON [SpecialistBranches] ([BranchId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_SpecialistBranches_SpecialistId] ON [SpecialistBranches] ([SpecialistId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Specialists_CenterId_IsActive] ON [Specialists] ([CenterId], [IsActive]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_Specialists_UserId] ON [Specialists] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_SpecialistSchedules_BranchId] ON [SpecialistSchedules] ([BranchId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SpecialistSchedules_SpecialistId_BranchId_DayOfWeek] ON [SpecialistSchedules] ([SpecialistId], [BranchId], [DayOfWeek]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_SpecialistTimeOffs_SpecialistId] ON [SpecialistTimeOffs] ([SpecialistId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_TherapyGoals_ChildId] ON [TherapyGoals] ([ChildId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_TherapyProgress_ChildId] ON [TherapyProgress] ([ChildId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_TherapyRooms_BranchId] ON [TherapyRooms] ([BranchId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_UserConsents_UserId] ON [UserConsents] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    CREATE INDEX [IX_UserPreferences_UserId] ON [UserPreferences] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144016_InitialKalamakSchema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207144016_InitialKalamakSchema', N'8.0.22');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144638_AuthenticationEntities'
)
BEGIN
    DROP INDEX [IX_RefreshTokens_UserId] ON [RefreshTokens];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144638_AuthenticationEntities'
)
BEGIN
    DECLARE @var0 sysname;
    SELECT @var0 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[RefreshTokens]') AND [c].[name] = N'TokenHash');
    IF @var0 IS NOT NULL EXEC(N'ALTER TABLE [RefreshTokens] DROP CONSTRAINT [' + @var0 + '];');
    ALTER TABLE [RefreshTokens] ALTER COLUMN [TokenHash] nvarchar(64) NOT NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144638_AuthenticationEntities'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RefreshTokens_TokenHash] ON [RefreshTokens] ([TokenHash]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144638_AuthenticationEntities'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_UserId_ExpiresAt] ON [RefreshTokens] ([UserId], [ExpiresAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207144638_AuthenticationEntities'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207144638_AuthenticationEntities', N'8.0.22');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207145047_SpecialistServicesAndSchedules'
)
BEGIN
    CREATE TABLE [SpecialistServices] (
        [Id] uniqueidentifier NOT NULL,
        [SpecialistId] uniqueidentifier NOT NULL,
        [ServiceId] uniqueidentifier NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_SpecialistServices] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SpecialistServices_Services_ServiceId] FOREIGN KEY ([ServiceId]) REFERENCES [Services] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SpecialistServices_Specialists_SpecialistId] FOREIGN KEY ([SpecialistId]) REFERENCES [Specialists] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207145047_SpecialistServicesAndSchedules'
)
BEGIN
    CREATE INDEX [IX_SpecialistServices_ServiceId] ON [SpecialistServices] ([ServiceId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207145047_SpecialistServicesAndSchedules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SpecialistServices_SpecialistId_ServiceId] ON [SpecialistServices] ([SpecialistId], [ServiceId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207145047_SpecialistServicesAndSchedules'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207145047_SpecialistServicesAndSchedules', N'8.0.22');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207145347_ChildPrivacyAndGuardians'
)
BEGIN
    ALTER TABLE [Children] DROP CONSTRAINT [CK_Children_Consent];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207145347_ChildPrivacyAndGuardians'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207145347_ChildPrivacyAndGuardians', N'8.0.22');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    ALTER TABLE [Comments] DROP CONSTRAINT [FK_Comments_AspNetUsers_AuthorId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    ALTER TABLE [GroupMembers] DROP CONSTRAINT [FK_GroupMembers_AspNetUsers_UserId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    ALTER TABLE [PostLikes] DROP CONSTRAINT [FK_PostLikes_AspNetUsers_UserId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    ALTER TABLE [PostReports] DROP CONSTRAINT [FK_PostReports_AspNetUsers_ReporterId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    DROP INDEX [IX_PostReports_PostId] ON [PostReports];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    DROP INDEX [IX_PostLikes_PostId] ON [PostLikes];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    DROP INDEX [IX_GroupMembers_GroupId] ON [GroupMembers];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    DECLARE @var1 sysname;
    SELECT @var1 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[PostReports]') AND [c].[name] = N'Reason');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [PostReports] DROP CONSTRAINT [' + @var1 + '];');
    ALTER TABLE [PostReports] ALTER COLUMN [Reason] nvarchar(1000) NOT NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    DECLARE @var2 sysname;
    SELECT @var2 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ParentGroups]') AND [c].[name] = N'NameEn');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [ParentGroups] DROP CONSTRAINT [' + @var2 + '];');
    ALTER TABLE [ParentGroups] ALTER COLUMN [NameEn] nvarchar(200) NOT NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    DECLARE @var3 sysname;
    SELECT @var3 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ParentGroups]') AND [c].[name] = N'NameAr');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [ParentGroups] DROP CONSTRAINT [' + @var3 + '];');
    ALTER TABLE [ParentGroups] ALTER COLUMN [NameAr] nvarchar(200) NOT NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    CREATE INDEX [IX_PostReports_PostId_IsResolved_CreatedAt] ON [PostReports] ([PostId], [IsResolved], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PostLikes_PostId_UserId] ON [PostLikes] ([PostId], [UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    CREATE INDEX [IX_ParentGroups_NameAr_IsActive] ON [ParentGroups] ([NameAr], [IsActive]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    CREATE UNIQUE INDEX [IX_GroupMembers_GroupId_UserId] ON [GroupMembers] ([GroupId], [UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    ALTER TABLE [Comments] ADD CONSTRAINT [FK_Comments_AspNetUsers_AuthorId] FOREIGN KEY ([AuthorId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    ALTER TABLE [GroupMembers] ADD CONSTRAINT [FK_GroupMembers_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    ALTER TABLE [PostLikes] ADD CONSTRAINT [FK_PostLikes_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    ALTER TABLE [PostReports] ADD CONSTRAINT [FK_PostReports_AspNetUsers_ReporterId] FOREIGN KEY ([ReporterId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207150531_SocialCommunityEntities'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207150531_SocialCommunityEntities', N'8.0.22');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207152209_AdministrationSettings'
)
BEGIN
    CREATE TABLE [SystemSettings] (
        [Id] uniqueidentifier NOT NULL,
        [Key] nvarchar(200) NOT NULL,
        [Value] nvarchar(4000) NOT NULL,
        [IsPublic] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_SystemSettings] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207152209_AdministrationSettings'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SystemSettings_Key] ON [SystemSettings] ([Key]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207152209_AdministrationSettings'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207152209_AdministrationSettings', N'8.0.22');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [CenterPosts] DROP CONSTRAINT [FK_CenterPosts_Posts_PostId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [Comments] DROP CONSTRAINT [FK_Comments_Posts_PostId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [GroupPosts] DROP CONSTRAINT [FK_GroupPosts_ParentGroups_GroupId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [GroupPosts] DROP CONSTRAINT [FK_GroupPosts_Posts_PostId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [PostLikes] DROP CONSTRAINT [FK_PostLikes_Posts_PostId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [PostMedia] DROP CONSTRAINT [FK_PostMedia_Posts_PostId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [PostReports] DROP CONSTRAINT [FK_PostReports_Posts_PostId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [Posts] DROP CONSTRAINT [FK_Posts_AspNetUsers_AuthorId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [Posts] DROP CONSTRAINT [FK_Posts_Centers_CenterId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [Posts] DROP CONSTRAINT [FK_Posts_ParentGroups_GroupId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    DROP INDEX [IX_GroupPosts_GroupId] ON [GroupPosts];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    CREATE UNIQUE INDEX [IX_GroupPosts_GroupId_PostId] ON [GroupPosts] ([GroupId], [PostId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CenterPosts_CenterId_PostId] ON [CenterPosts] ([CenterId], [PostId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [CenterPosts] ADD CONSTRAINT [FK_CenterPosts_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [Comments] ADD CONSTRAINT [FK_Comments_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [GroupPosts] ADD CONSTRAINT [FK_GroupPosts_ParentGroups_GroupId] FOREIGN KEY ([GroupId]) REFERENCES [ParentGroups] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [GroupPosts] ADD CONSTRAINT [FK_GroupPosts_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [PostLikes] ADD CONSTRAINT [FK_PostLikes_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [PostMedia] ADD CONSTRAINT [FK_PostMedia_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [PostReports] ADD CONSTRAINT [FK_PostReports_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [Posts] ADD CONSTRAINT [FK_Posts_AspNetUsers_AuthorId] FOREIGN KEY ([AuthorId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [Posts] ADD CONSTRAINT [FK_Posts_Centers_CenterId] FOREIGN KEY ([CenterId]) REFERENCES [Centers] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    ALTER TABLE [Posts] ADD CONSTRAINT [FK_Posts_ParentGroups_GroupId] FOREIGN KEY ([GroupId]) REFERENCES [ParentGroups] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207153627_FixSocialCascadePaths'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207153627_FixSocialCascadePaths', N'8.0.22');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207220616_FixAuditActorForeignKeys'
)
BEGIN
    ALTER TABLE [AuditLogs] DROP CONSTRAINT [FK_AuditLogs_AspNetUsers_ActorId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207220616_FixAuditActorForeignKeys'
)
BEGIN
    ALTER TABLE [SensitiveDataAccessLogs] DROP CONSTRAINT [FK_SensitiveDataAccessLogs_AspNetUsers_ActorId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207220616_FixAuditActorForeignKeys'
)
BEGIN
    DROP INDEX [IX_SensitiveDataAccessLogs_ActorId] ON [SensitiveDataAccessLogs];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207220616_FixAuditActorForeignKeys'
)
BEGIN
    DROP INDEX [IX_AuditLogs_ActorId] ON [AuditLogs];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207220616_FixAuditActorForeignKeys'
)
BEGIN
    DECLARE @var4 sysname;
    SELECT @var4 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[SensitiveDataAccessLogs]') AND [c].[name] = N'ActorId');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [SensitiveDataAccessLogs] DROP CONSTRAINT [' + @var4 + '];');
    ALTER TABLE [SensitiveDataAccessLogs] DROP COLUMN [ActorId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207220616_FixAuditActorForeignKeys'
)
BEGIN
    DECLARE @var5 sysname;
    SELECT @var5 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[AuditLogs]') AND [c].[name] = N'ActorId');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [AuditLogs] DROP CONSTRAINT [' + @var5 + '];');
    ALTER TABLE [AuditLogs] DROP COLUMN [ActorId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207220616_FixAuditActorForeignKeys'
)
BEGIN
    CREATE INDEX [IX_SensitiveDataAccessLogs_ActorUserId] ON [SensitiveDataAccessLogs] ([ActorUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207220616_FixAuditActorForeignKeys'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_ActorUserId] ON [AuditLogs] ([ActorUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207220616_FixAuditActorForeignKeys'
)
BEGIN
    ALTER TABLE [AuditLogs] ADD CONSTRAINT [FK_AuditLogs_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207220616_FixAuditActorForeignKeys'
)
BEGIN
    ALTER TABLE [SensitiveDataAccessLogs] ADD CONSTRAINT [FK_SensitiveDataAccessLogs_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207220616_FixAuditActorForeignKeys'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207220616_FixAuditActorForeignKeys', N'8.0.22');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    ALTER TABLE [Appointments] DROP CONSTRAINT [FK_Appointments_CenterBranches_BranchId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    ALTER TABLE [SpecialistAvailabilities] DROP CONSTRAINT [FK_SpecialistAvailabilities_CenterBranches_BranchId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    ALTER TABLE [SpecialistSchedules] DROP CONSTRAINT [FK_SpecialistSchedules_CenterBranches_BranchId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    ALTER TABLE [TherapyRooms] DROP CONSTRAINT [FK_TherapyRooms_CenterBranches_BranchId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    DROP TABLE [SpecialistBranches];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    DROP TABLE [CenterBranches];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    DROP INDEX [IX_TherapyRooms_BranchId] ON [TherapyRooms];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    DROP INDEX [IX_SpecialistSchedules_BranchId] ON [SpecialistSchedules];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    DROP INDEX [IX_SpecialistSchedules_SpecialistId_BranchId_DayOfWeek] ON [SpecialistSchedules];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    DROP INDEX [IX_SpecialistAvailabilities_BranchId] ON [SpecialistAvailabilities];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    DROP INDEX [IX_Appointments_BranchId] ON [Appointments];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    DECLARE @var6 sysname;
    SELECT @var6 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[TherapyRooms]') AND [c].[name] = N'BranchId');
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [TherapyRooms] DROP CONSTRAINT [' + @var6 + '];');
    ALTER TABLE [TherapyRooms] DROP COLUMN [BranchId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    DECLARE @var7 sysname;
    SELECT @var7 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[SpecialistTimeOffs]') AND [c].[name] = N'BranchId');
    IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [SpecialistTimeOffs] DROP CONSTRAINT [' + @var7 + '];');
    ALTER TABLE [SpecialistTimeOffs] DROP COLUMN [BranchId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    DECLARE @var8 sysname;
    SELECT @var8 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[SpecialistSchedules]') AND [c].[name] = N'BranchId');
    IF @var8 IS NOT NULL EXEC(N'ALTER TABLE [SpecialistSchedules] DROP CONSTRAINT [' + @var8 + '];');
    ALTER TABLE [SpecialistSchedules] DROP COLUMN [BranchId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    DECLARE @var9 sysname;
    SELECT @var9 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[SpecialistAvailabilities]') AND [c].[name] = N'BranchId');
    IF @var9 IS NOT NULL EXEC(N'ALTER TABLE [SpecialistAvailabilities] DROP CONSTRAINT [' + @var9 + '];');
    ALTER TABLE [SpecialistAvailabilities] DROP COLUMN [BranchId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    DECLARE @var10 sysname;
    SELECT @var10 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Appointments]') AND [c].[name] = N'BranchId');
    IF @var10 IS NOT NULL EXEC(N'ALTER TABLE [Appointments] DROP CONSTRAINT [' + @var10 + '];');
    ALTER TABLE [Appointments] DROP COLUMN [BranchId];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    ALTER TABLE [Centers] ADD [IsPrimary] bit NOT NULL DEFAULT CAST(1 AS bit);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SpecialistSchedules_SpecialistId_DayOfWeek] ON [SpecialistSchedules] ([SpecialistId], [DayOfWeek]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Centers_IsPrimary] ON [Centers] ([IsPrimary]) WHERE [IsPrimary] = 1');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207223655_SingleCenterNoBranches'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207223655_SingleCenterNoBranches', N'8.0.22');
END;
GO

COMMIT;
GO

