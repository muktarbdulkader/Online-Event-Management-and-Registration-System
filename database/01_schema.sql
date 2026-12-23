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
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE TABLE [Categories] (
        [CategoryId] int NOT NULL IDENTITY,
        [CategoryName] nvarchar(80) NOT NULL,
        [Description] nvarchar(250) NULL,
        CONSTRAINT [PK_Categories] PRIMARY KEY ([CategoryId])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE TABLE [Roles] (
        [RoleId] int NOT NULL IDENTITY,
        [RoleName] nvarchar(30) NOT NULL,
        CONSTRAINT [PK_Roles] PRIMARY KEY ([RoleId]),
        CONSTRAINT [CK_Roles_RoleName] CHECK ([RoleName] IN ('Administrator','Organizer','Participant'))
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE TABLE [Users] (
        [UserId] int NOT NULL IDENTITY,
        [FullName] nvarchar(100) NOT NULL,
        [Email] nvarchar(150) NOT NULL,
        [PasswordHash] nvarchar(255) NOT NULL,
        [Phone] nvarchar(20) NULL,
        [RoleId] int NOT NULL,
        [AccountStatus] nvarchar(20) NOT NULL DEFAULT ('Active'),
        [CreatedAt] DATETIME2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Users] PRIMARY KEY ([UserId]),
        CONSTRAINT [CK_Users_AccountStatus] CHECK ([AccountStatus] IN ('Active','Suspended')),
        CONSTRAINT [FK_Users_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([RoleId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE TABLE [ActivityLogs] (
        [LogId] int NOT NULL IDENTITY,
        [UserId] int NULL,
        [Action] nvarchar(100) NOT NULL,
        [Details] nvarchar(300) NULL,
        [CreatedAt] DATETIME2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_ActivityLogs] PRIMARY KEY ([LogId]),
        CONSTRAINT [FK_ActivityLogs_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE TABLE [Events] (
        [EventId] int NOT NULL IDENTITY,
        [OrganizerId] int NOT NULL,
        [CategoryId] int NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [Location] nvarchar(200) NOT NULL,
        [StartDateTime] DATETIME2 NOT NULL,
        [EndDateTime] DATETIME2 NULL,
        [Capacity] int NOT NULL,
        [RegistrationDeadline] DATETIME2 NOT NULL,
        [Status] nvarchar(20) NOT NULL DEFAULT ('Pending'),
        [RejectionReason] nvarchar(300) NULL,
        [ReviewedBy] int NULL,
        [ReviewedAt] DATETIME2 NULL,
        [PublishedAt] DATETIME2 NULL,
        [CancelledAt] DATETIME2 NULL,
        [CreatedAt] DATETIME2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Events] PRIMARY KEY ([EventId]),
        CONSTRAINT [CK_Events_Capacity] CHECK ([Capacity] > 0),
        CONSTRAINT [CK_Events_EndDateTime] CHECK ([EndDateTime] IS NULL OR [EndDateTime] > [StartDateTime]),
        CONSTRAINT [CK_Events_RegistrationDeadline] CHECK ([RegistrationDeadline] < [StartDateTime]),
        CONSTRAINT [CK_Events_RejectionReason] CHECK ([Status] <> 'Rejected' OR [RejectionReason] IS NOT NULL),
        CONSTRAINT [CK_Events_Status] CHECK ([Status] IN ('Pending','Approved','Rejected','Published','Cancelled')),
        CONSTRAINT [FK_Events_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([CategoryId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Events_Users_OrganizerId] FOREIGN KEY ([OrganizerId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Events_Users_ReviewedBy] FOREIGN KEY ([ReviewedBy]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE TABLE [Notifications] (
        [NotificationId] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [Type] nvarchar(30) NOT NULL,
        [Message] nvarchar(300) NOT NULL,
        [IsRead] bit NOT NULL DEFAULT CAST(0 AS bit),
        [CreatedAt] DATETIME2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([NotificationId]),
        CONSTRAINT [CK_Notifications_Type] CHECK ([Type] IN ('RegistrationConfirmed','EventApproved','EventRejected','EventUpdated','EventCancelled')),
        CONSTRAINT [FK_Notifications_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE TABLE [Registrations] (
        [RegistrationId] int NOT NULL IDENTITY,
        [RegistrationCode] nvarchar(30) NOT NULL,
        [EventId] int NOT NULL,
        [ParticipantId] int NOT NULL,
        [Status] nvarchar(20) NOT NULL DEFAULT ('Confirmed'),
        [RegisteredAt] DATETIME2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CancelledAt] DATETIME2 NULL,
        CONSTRAINT [PK_Registrations] PRIMARY KEY ([RegistrationId]),
        CONSTRAINT [CK_Registrations_Status] CHECK ([Status] IN ('Confirmed','Cancelled')),
        CONSTRAINT [FK_Registrations_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([EventId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Registrations_Users_ParticipantId] FOREIGN KEY ([ParticipantId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE TABLE [Attendance] (
        [AttendanceId] int NOT NULL IDENTITY,
        [RegistrationId] int NOT NULL,
        [CheckedInAt] DATETIME2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Attendance] PRIMARY KEY ([AttendanceId]),
        CONSTRAINT [FK_Attendance_Registrations_RegistrationId] FOREIGN KEY ([RegistrationId]) REFERENCES [Registrations] ([RegistrationId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ActivityLogs_UserId] ON [ActivityLogs] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Attendance_RegistrationId] ON [Attendance] ([RegistrationId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Categories_CategoryName] ON [Categories] ([CategoryName]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Events_CategoryId] ON [Events] ([CategoryId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Events_OrganizerId] ON [Events] ([OrganizerId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Events_ReviewedBy] ON [Events] ([ReviewedBy]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Notifications_UserId] ON [Notifications] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Registrations_EventId_ParticipantId_Confirmed] ON [Registrations] ([EventId], [ParticipantId]) WHERE [Status] = ''Confirmed''');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Registrations_ParticipantId] ON [Registrations] ([ParticipantId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Registrations_RegistrationCode] ON [Registrations] ([RegistrationCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Roles_RoleName] ON [Roles] ([RoleName]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Users_RoleId] ON [Users] ([RoleId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261223042346_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261223042346_InitialCreate', N'8.0.11');
END;
GO

COMMIT;
GO

