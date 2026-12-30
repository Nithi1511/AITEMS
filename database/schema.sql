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
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE TABLE [Departments] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(48) NOT NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAt] datetime2(0) NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Departments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE TABLE [LeaveTypes] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(48) NOT NULL,
        [DaysAllowed] int NOT NULL,
        [Period] nvarchar(24) NOT NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAt] datetime2(0) NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_LeaveTypes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE TABLE [Designations] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(48) NOT NULL,
        [DepartmentId] uniqueidentifier NOT NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAt] datetime2(0) NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Designations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Designations_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE TABLE [Employees] (
        [Id] uniqueidentifier NOT NULL,
        [EmployeeCode] nvarchar(12) NOT NULL,
        [FirstName] nvarchar(48) NOT NULL,
        [LastName] nvarchar(48) NOT NULL,
        [Email] nvarchar(100) NOT NULL,
        [Phone] nvarchar(10) NULL,
        [Address] nvarchar(500) NULL,
        [DateOfBirth] date NULL,
        [DateOfJoining] date NOT NULL,
        [Gender] nvarchar(24) NULL,
        [MaritalStatus] nvarchar(24) NULL,
        [DepartmentId] uniqueidentifier NOT NULL,
        [DesignationId] uniqueidentifier NOT NULL,
        [ManagerId] uniqueidentifier NULL,
        [IsAdmin] bit NOT NULL,
        [IsManager] bit NOT NULL,
        [Status] nvarchar(24) NOT NULL,
        [PhotoPath] nvarchar(260) NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAt] datetime2(0) NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Employees] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Employees_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Employees_Designations_DesignationId] FOREIGN KEY ([DesignationId]) REFERENCES [Designations] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Employees_Employees_ManagerId] FOREIGN KEY ([ManagerId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE TABLE [LeaveRequests] (
        [Id] uniqueidentifier NOT NULL,
        [LeaveTypeId] uniqueidentifier NOT NULL,
        [FromDate] date NOT NULL,
        [FromPortion] nvarchar(24) NOT NULL,
        [ToDate] date NOT NULL,
        [ToPortion] nvarchar(24) NOT NULL,
        [NumberOfDays] decimal(5,1) NOT NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAt] datetime2(0) NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [IsDeleted] bit NOT NULL,
        [EmployeeId] uniqueidentifier NOT NULL,
        [Reason] nvarchar(500) NULL,
        [Status] nvarchar(24) NOT NULL,
        [DeclineReason] nvarchar(250) NULL,
        [DecidedBy] uniqueidentifier NULL,
        [DecidedAt] datetime2(0) NULL,
        CONSTRAINT [PK_LeaveRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LeaveRequests_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_LeaveRequests_LeaveTypes_LeaveTypeId] FOREIGN KEY ([LeaveTypeId]) REFERENCES [LeaveTypes] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE TABLE [Notifications] (
        [Id] uniqueidentifier NOT NULL,
        [RecipientId] uniqueidentifier NOT NULL,
        [SenderId] uniqueidentifier NULL,
        [Kind] nvarchar(24) NOT NULL,
        [RequestId] uniqueidentifier NOT NULL,
        [Message] nvarchar(255) NOT NULL,
        [IsRead] bit NOT NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAt] datetime2(0) NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Notifications_Employees_RecipientId] FOREIGN KEY ([RecipientId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Notifications_Employees_SenderId] FOREIGN KEY ([SenderId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE TABLE [PermissionRequests] (
        [Id] uniqueidentifier NOT NULL,
        [Date] date NOT NULL,
        [FromTime] time(0) NOT NULL,
        [ToTime] time(0) NOT NULL,
        [DurationMinutes] int NOT NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAt] datetime2(0) NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [IsDeleted] bit NOT NULL,
        [EmployeeId] uniqueidentifier NOT NULL,
        [Reason] nvarchar(500) NULL,
        [Status] nvarchar(24) NOT NULL,
        [DeclineReason] nvarchar(250) NULL,
        [DecidedBy] uniqueidentifier NULL,
        [DecidedAt] datetime2(0) NULL,
        CONSTRAINT [PK_PermissionRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PermissionRequests_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE TABLE [UserAccounts] (
        [Id] uniqueidentifier NOT NULL,
        [EmployeeId] uniqueidentifier NOT NULL,
        [UserName] nvarchar(100) NOT NULL,
        [PasswordHash] nvarchar(256) NOT NULL,
        [LastLoginAt] datetime2(0) NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAt] datetime2(0) NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_UserAccounts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserAccounts_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE TABLE [PasswordHistory] (
        [Id] uniqueidentifier NOT NULL,
        [UserAccountId] uniqueidentifier NOT NULL,
        [PasswordHash] nvarchar(256) NOT NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAt] datetime2(0) NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_PasswordHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PasswordHistory_UserAccounts_UserAccountId] FOREIGN KEY ([UserAccountId]) REFERENCES [UserAccounts] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE TABLE [PasswordResetCodes] (
        [Id] uniqueidentifier NOT NULL,
        [UserAccountId] uniqueidentifier NOT NULL,
        [CodeHash] nvarchar(256) NOT NULL,
        [ExpiresAt] datetime2(0) NOT NULL,
        [UsedAt] datetime2(0) NULL,
        [FailedAttempts] int NOT NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAt] datetime2(0) NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_PasswordResetCodes] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PasswordResetCodes_UserAccounts_UserAccountId] FOREIGN KEY ([UserAccountId]) REFERENCES [UserAccounts] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Departments_Name] ON [Departments] ([Name]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Designations_DepartmentId_Name] ON [Designations] ([DepartmentId], [Name]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Employees_DepartmentId] ON [Employees] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Employees_DesignationId] ON [Employees] ([DesignationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Employees_Email] ON [Employees] ([Email]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Employees_EmployeeCode] ON [Employees] ([EmployeeCode]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Employees_ManagerId] ON [Employees] ([ManagerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Employees_Phone] ON [Employees] ([Phone]) WHERE [IsDeleted] = 0 AND [Phone] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_LeaveRequests_EmployeeId_FromDate] ON [LeaveRequests] ([EmployeeId], [FromDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_LeaveRequests_LeaveTypeId] ON [LeaveRequests] ([LeaveTypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_LeaveRequests_Status] ON [LeaveRequests] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_LeaveTypes_Name] ON [LeaveTypes] ([Name]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Notifications_RecipientId_IsRead] ON [Notifications] ([RecipientId], [IsRead]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Notifications_SenderId] ON [Notifications] ([SenderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PasswordHistory_UserAccountId] ON [PasswordHistory] ([UserAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PasswordResetCodes_UserAccountId] ON [PasswordResetCodes] ([UserAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PermissionRequests_EmployeeId_Date] ON [PermissionRequests] ([EmployeeId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PermissionRequests_Status] ON [PermissionRequests] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_UserAccounts_EmployeeId] ON [UserAccounts] ([EmployeeId]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_UserAccounts_UserName] ON [UserAccounts] ([UserName]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228120943_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261228120943_InitialCreate', N'10.0.16');
END;

COMMIT;
GO

