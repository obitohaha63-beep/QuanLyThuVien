-- Generated from Library.Server EF Core migrations.
-- Re-run scripts/database/Generate-DatabaseScript.ps1 after adding a migration.
-- Run the server once after this script to insert roles and demo data from SeedData.
IF DB_ID(N'LibraryUniversityPoc20261023') IS NULL
BEGIN
    CREATE DATABASE [LibraryUniversityPoc20261023];
END;
GO
USE [LibraryUniversityPoc20261023];
GO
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
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [FullName] nvarchar(max) NOT NULL,
        [Active] bit NOT NULL,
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

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE TABLE [Authors] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(120) NOT NULL,
        CONSTRAINT [PK_Authors] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE TABLE [Categories] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(120) NOT NULL,
        CONSTRAINT [PK_Categories] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE TABLE [Policies] (
        [Id] int NOT NULL IDENTITY,
        [LoanLimit] int NOT NULL,
        [LoanDays] int NOT NULL,
        [BlockIfOverdue] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Policies] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE TABLE [Publishers] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(120) NOT NULL,
        CONSTRAINT [PK_Publishers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE TABLE [Loans] (
        [Id] int NOT NULL IDENTITY,
        [ReaderId] nvarchar(450) NOT NULL,
        [StaffId] nvarchar(450) NOT NULL,
        [RequestKey] uniqueidentifier NOT NULL,
        [RequestFingerprint] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [PolicyVersionId] int NOT NULL,
        CONSTRAINT [PK_Loans] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Loans_AspNetUsers_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Loans_AspNetUsers_StaffId] FOREIGN KEY ([StaffId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Loans_Policies_PolicyVersionId] FOREIGN KEY ([PolicyVersionId]) REFERENCES [Policies] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE TABLE [Books] (
        [Id] int NOT NULL IDENTITY,
        [Title] nvarchar(200) NOT NULL,
        [Isbn] nvarchar(20) NOT NULL,
        [Year] int NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [ImagePath] nvarchar(max) NOT NULL,
        [Active] bit NOT NULL,
        [CategoryId] int NOT NULL,
        [PublisherId] int NOT NULL,
        CONSTRAINT [PK_Books] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Books_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Books_Publishers_PublisherId] FOREIGN KEY ([PublisherId]) REFERENCES [Publishers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE TABLE [AuthorBook] (
        [AuthorsId] int NOT NULL,
        [BooksId] int NOT NULL,
        CONSTRAINT [PK_AuthorBook] PRIMARY KEY ([AuthorsId], [BooksId]),
        CONSTRAINT [FK_AuthorBook_Authors_AuthorsId] FOREIGN KEY ([AuthorsId]) REFERENCES [Authors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AuthorBook_Books_BooksId] FOREIGN KEY ([BooksId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE TABLE [Copies] (
        [Id] int NOT NULL IDENTITY,
        [BookId] int NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Location] nvarchar(80) NOT NULL,
        [Status] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Copies] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Copy_Status] CHECK ([Status] IN ('AVAILABLE','ON_LOAN','INACTIVE')),
        CONSTRAINT [FK_Copies_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE TABLE [LoanItems] (
        [Id] int NOT NULL IDENTITY,
        [LoanId] int NOT NULL,
        [BookCopyId] int NOT NULL,
        [DueDate] date NOT NULL,
        [ReturnedAt] datetime2 NULL,
        [ReturnedBy] nvarchar(max) NULL,
        [Status] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_LoanItems] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_LoanItem_Return] CHECK (([Status] = 'ON_LOAN' AND [ReturnedAt] IS NULL) OR ([Status] = 'RETURNED' AND [ReturnedAt] IS NOT NULL)),
        CONSTRAINT [FK_LoanItems_Copies_BookCopyId] FOREIGN KEY ([BookCopyId]) REFERENCES [Copies] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_LoanItems_Loans_LoanId] FOREIGN KEY ([LoanId]) REFERENCES [Loans] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuthorBook_BooksId] ON [AuthorBook] ([BooksId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Books_CategoryId] ON [Books] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Books_Isbn] ON [Books] ([Isbn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Books_PublisherId] ON [Books] ([PublisherId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Copies_BookId] ON [Copies] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Copies_Code] ON [Copies] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_LoanItems_BookCopyId] ON [LoanItems] ([BookCopyId]) WHERE [Status] = ''ON_LOAN''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_LoanItems_LoanId] ON [LoanItems] ([LoanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Loans_PolicyVersionId] ON [Loans] ([PolicyVersionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Loans_ReaderId] ON [Loans] ([ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Loans_StaffId_RequestKey] ON [Loans] ([StaffId], [RequestKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023043127_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261023043127_InitialCreate', N'9.0.21');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    ALTER TABLE [Copies] DROP CONSTRAINT [CK_Copy_Status];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    ALTER TABLE [Policies] ADD [AnnualCardFee] decimal(18,2) NOT NULL DEFAULT 50000.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    ALTER TABLE [Policies] ADD [CardYears] int NOT NULL DEFAULT 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    ALTER TABLE [Policies] ADD [DamageFine] decimal(18,2) NOT NULL DEFAULT 50000.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    ALTER TABLE [Policies] ADD [HoldDays] int NOT NULL DEFAULT 3;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    ALTER TABLE [Policies] ADD [LateFinePerDay] decimal(18,2) NOT NULL DEFAULT 1000.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    ALTER TABLE [Policies] ADD [LostFine] decimal(18,2) NOT NULL DEFAULT 200000.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    ALTER TABLE [Policies] ADD [RenewalDays] int NOT NULL DEFAULT 7;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    ALTER TABLE [Policies] ADD [RenewalLimit] int NOT NULL DEFAULT 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    ALTER TABLE [Policies] ADD [ReservationLimit] int NOT NULL DEFAULT 3;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    ALTER TABLE [LoanItems] ADD [RenewalCount] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [Address] nvarchar(max) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [CardExpiresOn] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [CardLocked] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [CardNumber] nvarchar(max) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    CREATE TABLE [BookCategories] (
        [BookId] int NOT NULL,
        [CategoriesId] int NOT NULL,
        CONSTRAINT [PK_BookCategories] PRIMARY KEY ([BookId], [CategoriesId]),
        CONSTRAINT [FK_BookCategories_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BookCategories_Categories_CategoriesId] FOREIGN KEY ([CategoriesId]) REFERENCES [Categories] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    CREATE TABLE [BorrowRequests] (
        [Id] int NOT NULL IDENTITY,
        [ReaderId] nvarchar(450) NOT NULL,
        [BookCopyId] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [Status] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_BorrowRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BorrowRequests_AspNetUsers_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BorrowRequests_Copies_BookCopyId] FOREIGN KEY ([BookCopyId]) REFERENCES [Copies] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    CREATE TABLE [Fines] (
        [Id] int NOT NULL IDENTITY,
        [ReaderId] nvarchar(450) NOT NULL,
        [LoanItemId] int NULL,
        [Type] nvarchar(max) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Paid] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [PaidAt] datetime2 NULL,
        CONSTRAINT [PK_Fines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Fines_AspNetUsers_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    CREATE TABLE [ReaderFees] (
        [Id] int NOT NULL IDENTITY,
        [ReaderId] nvarchar(450) NOT NULL,
        [StartYear] int NOT NULL,
        [Years] int NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Paid] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [PaidAt] datetime2 NULL,
        CONSTRAINT [PK_ReaderFees] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReaderFees_AspNetUsers_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    CREATE TABLE [Reservations] (
        [Id] int NOT NULL IDENTITY,
        [ReaderId] nvarchar(450) NOT NULL,
        [BookId] int NOT NULL,
        [BookCopyId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ReadyUntil] datetime2 NULL,
        [Status] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_Reservations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Reservations_AspNetUsers_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Reservations_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Reservations_Copies_BookCopyId] FOREIGN KEY ([BookCopyId]) REFERENCES [Copies] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    CREATE TABLE [Reviews] (
        [Id] int NOT NULL IDENTITY,
        [ReaderId] nvarchar(450) NOT NULL,
        [BookId] int NOT NULL,
        [Stars] int NOT NULL,
        [Comment] nvarchar(1000) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_Reviews] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Reviews_AspNetUsers_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Reviews_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    EXEC(N'ALTER TABLE [Copies] ADD CONSTRAINT [CK_Copy_Status] CHECK ([Status] IN (''AVAILABLE'',''ON_LOAN'',''ON_HOLD'',''DAMAGED'',''LOST'',''INACTIVE''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    CREATE INDEX [IX_BookCategories_CategoriesId] ON [BookCategories] ([CategoriesId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    INSERT INTO [BookCategories] ([BookId], [CategoriesId]) SELECT [Id], [CategoryId] FROM [Books];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_BorrowRequests_BookCopyId_Status] ON [BorrowRequests] ([BookCopyId], [Status]) WHERE [Status] = ''PENDING''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    CREATE INDEX [IX_BorrowRequests_ReaderId] ON [BorrowRequests] ([ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    CREATE INDEX [IX_Fines_ReaderId] ON [Fines] ([ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ReaderFees_ReaderId_StartYear_Years] ON [ReaderFees] ([ReaderId], [StartYear], [Years]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    CREATE INDEX [IX_Reservations_BookCopyId] ON [Reservations] ([BookCopyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    CREATE INDEX [IX_Reservations_BookId] ON [Reservations] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    CREATE INDEX [IX_Reservations_ReaderId_BookId_Status] ON [Reservations] ([ReaderId], [BookId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    CREATE INDEX [IX_Reviews_BookId] ON [Reviews] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Reviews_ReaderId_BookId] ON [Reviews] ([ReaderId], [BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022053_AddReaderOperations'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261112022053_AddReaderOperations', N'9.0.21');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022130_LinkFinesToLoans'
)
BEGIN
    CREATE INDEX [IX_Fines_LoanItemId] ON [Fines] ([LoanItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022130_LinkFinesToLoans'
)
BEGIN
    ALTER TABLE [Fines] ADD CONSTRAINT [FK_Fines_LoanItems_LoanItemId] FOREIGN KEY ([LoanItemId]) REFERENCES [LoanItems] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022130_LinkFinesToLoans'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261112022130_LinkFinesToLoans', N'9.0.21');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022329_AddUniqueMetadataNames'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Publishers_Name] ON [Publishers] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022329_AddUniqueMetadataNames'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Categories_Name] ON [Categories] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022329_AddUniqueMetadataNames'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Authors_Name] ON [Authors] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112022329_AddUniqueMetadataNames'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261112022329_AddUniqueMetadataNames', N'9.0.21');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112023713_AddBookLanguageAndPageCount'
)
BEGIN
    ALTER TABLE [Books] ADD [Language] nvarchar(60) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112023713_AddBookLanguageAndPageCount'
)
BEGIN
    ALTER TABLE [Books] ADD [PageCount] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112023713_AddBookLanguageAndPageCount'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261112023713_AddBookLanguageAndPageCount', N'9.0.21');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    ALTER TABLE [Reviews] ADD [ReaderProfileId] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    ALTER TABLE [Reservations] ADD [ReaderProfileId] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    ALTER TABLE [ReaderFees] ADD [ReaderProfileId] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    ALTER TABLE [Loans] ADD [ClosedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    ALTER TABLE [Loans] ADD [ReaderProfileId] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    ALTER TABLE [Loans] ADD [StaffProfileId] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    ALTER TABLE [Loans] ADD [Status] nvarchar(20) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    ALTER TABLE [Fines] ADD [ReaderProfileId] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    ALTER TABLE [BorrowRequests] ADD [ReaderProfileId] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    CREATE TABLE [Reader] (
        [Id] uniqueidentifier NOT NULL,
        [AccountId] nvarchar(450) NOT NULL,
        [CardCode] nvarchar(40) NOT NULL,
        [FullName] nvarchar(120) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [Phone] nvarchar(30) NOT NULL,
        [Address] nvarchar(300) NOT NULL,
        [CardExpiry] date NULL,
        [CardStatus] nvarchar(30) NOT NULL,
        [Active] bit NOT NULL,
        CONSTRAINT [PK_Reader] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Reader_AspNetUsers_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    CREATE TABLE [Staff] (
        [Id] uniqueidentifier NOT NULL,
        [AccountId] nvarchar(450) NOT NULL,
        [FullName] nvarchar(120) NOT NULL,
        [Position] nvarchar(40) NOT NULL,
        CONSTRAINT [PK_Staff] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Staff_AspNetUsers_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN

    INSERT INTO [Reader] ([Id], [AccountId], [CardCode], [FullName], [Email], [Phone], [Address], [CardExpiry], [CardStatus], [Active])
    SELECT NEWID(), u.[Id],
           COALESCE(NULLIF(u.[CardNumber], ''), 'TV' + LEFT(REPLACE(CONVERT(varchar(36), NEWID()), '-', ''), 18)),
           COALESCE(NULLIF(u.[FullName], ''), u.[UserName]),
           COALESCE(NULLIF(u.[Email], ''), u.[UserName] + '@library.local'),
           COALESCE(u.[PhoneNumber], ''), COALESCE(u.[Address], ''), u.[CardExpiresOn],
           CASE WHEN u.[CardLocked] = 1 THEN 'LOCKED'
                WHEN u.[CardExpiresOn] >= CONVERT(date, GETUTCDATE()) THEN 'ACTIVE'
                ELSE 'PENDING_ACTIVATION' END,
           u.[Active]
    FROM [AspNetUsers] u
    WHERE NOT EXISTS (SELECT 1 FROM [Reader] p WHERE p.[AccountId] = u.[Id])
      AND (
          EXISTS (
              SELECT 1
              FROM [AspNetUserRoles] ur
              JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId]
              WHERE ur.[UserId] = u.[Id] AND r.[Name] = 'Reader'
          )
          OR EXISTS (SELECT 1 FROM [Loans] x WHERE x.[ReaderId] = u.[Id])
          OR EXISTS (SELECT 1 FROM [BorrowRequests] x WHERE x.[ReaderId] = u.[Id])
          OR EXISTS (SELECT 1 FROM [Reservations] x WHERE x.[ReaderId] = u.[Id])
          OR EXISTS (SELECT 1 FROM [ReaderFees] x WHERE x.[ReaderId] = u.[Id])
          OR EXISTS (SELECT 1 FROM [Fines] x WHERE x.[ReaderId] = u.[Id])
          OR EXISTS (SELECT 1 FROM [Reviews] x WHERE x.[ReaderId] = u.[Id])
      );

    INSERT INTO [Staff] ([Id], [AccountId], [FullName], [Position])
    SELECT NEWID(), u.[Id], COALESCE(NULLIF(u.[FullName], ''), u.[UserName]),
           COALESCE((
               SELECT TOP (1) r.[Name]
               FROM [AspNetUserRoles] ur
               JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId]
               WHERE ur.[UserId] = u.[Id] AND r.[Name] IN ('Librarian', 'Manager')
               ORDER BY CASE WHEN r.[Name] = 'Manager' THEN 0 ELSE 1 END
           ), 'Librarian')
    FROM [AspNetUsers] u
    WHERE NOT EXISTS (SELECT 1 FROM [Staff] p WHERE p.[AccountId] = u.[Id])
      AND (
          EXISTS (
              SELECT 1
              FROM [AspNetUserRoles] ur
              JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId]
              WHERE ur.[UserId] = u.[Id] AND r.[Name] IN ('Librarian', 'Manager')
          )
          OR EXISTS (SELECT 1 FROM [Loans] x WHERE x.[StaffId] = u.[Id])
      );

    UPDATE x SET [ReaderProfileId] = p.[Id]
    FROM [Reviews] x JOIN [Reader] p ON p.[AccountId] = x.[ReaderId];
    UPDATE x SET [ReaderProfileId] = p.[Id]
    FROM [Reservations] x JOIN [Reader] p ON p.[AccountId] = x.[ReaderId];
    UPDATE x SET [ReaderProfileId] = p.[Id]
    FROM [ReaderFees] x JOIN [Reader] p ON p.[AccountId] = x.[ReaderId];
    UPDATE x SET [ReaderProfileId] = p.[Id]
    FROM [Fines] x JOIN [Reader] p ON p.[AccountId] = x.[ReaderId];
    UPDATE x SET [ReaderProfileId] = p.[Id]
    FROM [BorrowRequests] x JOIN [Reader] p ON p.[AccountId] = x.[ReaderId];
    UPDATE loan SET [ReaderProfileId] = r.[Id], [StaffProfileId] = s.[Id]
    FROM [Loans] loan
    JOIN [Reader] r ON r.[AccountId] = loan.[ReaderId]
    JOIN [Staff] s ON s.[AccountId] = loan.[StaffId];
    UPDATE [Loans] SET [Status] = CASE
        WHEN EXISTS (SELECT 1 FROM [LoanItems] item WHERE item.[LoanId] = [Loans].[Id] AND item.[Status] = 'ON_LOAN') THEN 'OPEN'
        ELSE 'CLOSED' END;

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    CREATE INDEX [IX_Reviews_ReaderProfileId] ON [Reviews] ([ReaderProfileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    CREATE INDEX [IX_Reservations_ReaderProfileId] ON [Reservations] ([ReaderProfileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    CREATE INDEX [IX_ReaderFees_ReaderProfileId] ON [ReaderFees] ([ReaderProfileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    CREATE INDEX [IX_Loans_ReaderProfileId] ON [Loans] ([ReaderProfileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    CREATE INDEX [IX_Loans_StaffProfileId] ON [Loans] ([StaffProfileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    CREATE INDEX [IX_Fines_ReaderProfileId] ON [Fines] ([ReaderProfileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    CREATE INDEX [IX_BorrowRequests_ReaderProfileId] ON [BorrowRequests] ([ReaderProfileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Reader_AccountId] ON [Reader] ([AccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Reader_CardCode] ON [Reader] ([CardCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Reader_Email] ON [Reader] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Staff_AccountId] ON [Staff] ([AccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    ALTER TABLE [BorrowRequests] ADD CONSTRAINT [FK_BorrowRequests_Reader_ReaderProfileId] FOREIGN KEY ([ReaderProfileId]) REFERENCES [Reader] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    ALTER TABLE [Fines] ADD CONSTRAINT [FK_Fines_Reader_ReaderProfileId] FOREIGN KEY ([ReaderProfileId]) REFERENCES [Reader] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    ALTER TABLE [Loans] ADD CONSTRAINT [FK_Loans_Reader_ReaderProfileId] FOREIGN KEY ([ReaderProfileId]) REFERENCES [Reader] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    ALTER TABLE [Loans] ADD CONSTRAINT [FK_Loans_Staff_StaffProfileId] FOREIGN KEY ([StaffProfileId]) REFERENCES [Staff] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    ALTER TABLE [ReaderFees] ADD CONSTRAINT [FK_ReaderFees_Reader_ReaderProfileId] FOREIGN KEY ([ReaderProfileId]) REFERENCES [Reader] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    ALTER TABLE [Reservations] ADD CONSTRAINT [FK_Reservations_Reader_ReaderProfileId] FOREIGN KEY ([ReaderProfileId]) REFERENCES [Reader] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    ALTER TABLE [Reviews] ADD CONSTRAINT [FK_Reviews_Reader_ReaderProfileId] FOREIGN KEY ([ReaderProfileId]) REFERENCES [Reader] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125112550_AddReaderStaffProfiles'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125112550_AddReaderStaffProfiles', N'9.0.21');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114258_LinkBorrowRequestToLoan'
)
BEGIN
    ALTER TABLE [BorrowRequests] ADD [LoanId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114258_LinkBorrowRequestToLoan'
)
BEGIN
    CREATE INDEX [IX_BorrowRequests_LoanId] ON [BorrowRequests] ([LoanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114258_LinkBorrowRequestToLoan'
)
BEGIN
    ALTER TABLE [BorrowRequests] ADD CONSTRAINT [FK_BorrowRequests_Loans_LoanId] FOREIGN KEY ([LoanId]) REFERENCES [Loans] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114258_LinkBorrowRequestToLoan'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125114258_LinkBorrowRequestToLoan', N'9.0.21');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [BorrowRequests] DROP CONSTRAINT [FK_BorrowRequests_AspNetUsers_ReaderId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [BorrowRequests] DROP CONSTRAINT [FK_BorrowRequests_Reader_ReaderProfileId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Fines] DROP CONSTRAINT [FK_Fines_AspNetUsers_ReaderId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Fines] DROP CONSTRAINT [FK_Fines_Reader_ReaderProfileId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Loans] DROP CONSTRAINT [FK_Loans_AspNetUsers_ReaderId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Loans] DROP CONSTRAINT [FK_Loans_AspNetUsers_StaffId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Loans] DROP CONSTRAINT [FK_Loans_Reader_ReaderProfileId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Loans] DROP CONSTRAINT [FK_Loans_Staff_StaffProfileId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [ReaderFees] DROP CONSTRAINT [FK_ReaderFees_AspNetUsers_ReaderId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [ReaderFees] DROP CONSTRAINT [FK_ReaderFees_Reader_ReaderProfileId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Reservations] DROP CONSTRAINT [FK_Reservations_AspNetUsers_ReaderId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Reservations] DROP CONSTRAINT [FK_Reservations_Reader_ReaderProfileId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Reviews] DROP CONSTRAINT [FK_Reviews_AspNetUsers_ReaderId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Reviews] DROP CONSTRAINT [FK_Reviews_Reader_ReaderProfileId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    DROP INDEX [IX_BorrowRequests_ReaderId] ON [BorrowRequests];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    DROP INDEX [IX_BorrowRequests_ReaderProfileId] ON [BorrowRequests];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    DROP INDEX [IX_Fines_ReaderId] ON [Fines];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    DROP INDEX [IX_Fines_ReaderProfileId] ON [Fines];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    DROP INDEX [IX_Loans_ReaderId] ON [Loans];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    DROP INDEX [IX_Loans_ReaderProfileId] ON [Loans];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    DROP INDEX [IX_Loans_StaffProfileId] ON [Loans];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    DROP INDEX [IX_Loans_StaffId_RequestKey] ON [Loans];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    DROP INDEX [IX_ReaderFees_ReaderProfileId] ON [ReaderFees];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    DROP INDEX [IX_ReaderFees_ReaderId_StartYear_Years] ON [ReaderFees];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    DROP INDEX [IX_Reservations_ReaderId_BookId_Status] ON [Reservations];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    DROP INDEX [IX_Reservations_ReaderProfileId] ON [Reservations];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    DROP INDEX [IX_Reviews_ReaderId_BookId] ON [Reviews];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    DROP INDEX [IX_Reviews_ReaderProfileId] ON [Reviews];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    EXEC sp_rename N'[Reader].[Id]', N'ReaderId', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    EXEC sp_rename N'[Staff].[Id]', N'StaffId', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    EXEC sp_rename N'[BorrowRequests].[ReaderId]', N'AccountId', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    EXEC sp_rename N'[BorrowRequests].[ReaderProfileId]', N'ReaderId', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    EXEC sp_rename N'[Fines].[ReaderId]', N'AccountId', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    EXEC sp_rename N'[Fines].[ReaderProfileId]', N'ReaderId', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    EXEC sp_rename N'[Loans].[ReaderId]', N'AccountId', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    EXEC sp_rename N'[Loans].[ReaderProfileId]', N'ReaderId', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    EXEC sp_rename N'[Loans].[StaffId]', N'StaffAccountId', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    EXEC sp_rename N'[Loans].[StaffProfileId]', N'StaffId', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    EXEC sp_rename N'[ReaderFees].[ReaderId]', N'AccountId', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    EXEC sp_rename N'[ReaderFees].[ReaderProfileId]', N'ReaderId', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    EXEC sp_rename N'[Reservations].[ReaderId]', N'AccountId', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    EXEC sp_rename N'[Reservations].[ReaderProfileId]', N'ReaderId', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    EXEC sp_rename N'[Reviews].[ReaderId]', N'AccountId', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    EXEC sp_rename N'[Reviews].[ReaderProfileId]', N'ReaderId', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    CREATE INDEX [IX_BorrowRequests_AccountId] ON [BorrowRequests] ([AccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    CREATE INDEX [IX_BorrowRequests_ReaderId] ON [BorrowRequests] ([ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    CREATE INDEX [IX_Fines_AccountId] ON [Fines] ([AccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    CREATE INDEX [IX_Fines_ReaderId] ON [Fines] ([ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    CREATE INDEX [IX_Loans_AccountId] ON [Loans] ([AccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    CREATE INDEX [IX_Loans_ReaderId] ON [Loans] ([ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Loans_StaffAccountId_RequestKey] ON [Loans] ([StaffAccountId], [RequestKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    CREATE INDEX [IX_Loans_StaffId] ON [Loans] ([StaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ReaderFees_AccountId_StartYear_Years] ON [ReaderFees] ([AccountId], [StartYear], [Years]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ReaderFees_ReaderId_StartYear_Years] ON [ReaderFees] ([ReaderId], [StartYear], [Years]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    CREATE INDEX [IX_Reservations_AccountId_BookId_Status] ON [Reservations] ([AccountId], [BookId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    CREATE INDEX [IX_Reservations_ReaderId] ON [Reservations] ([ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Reviews_AccountId_BookId] ON [Reviews] ([AccountId], [BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Reviews_ReaderId_BookId] ON [Reviews] ([ReaderId], [BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [BorrowRequests] ADD CONSTRAINT [FK_BorrowRequests_AspNetUsers_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [BorrowRequests] ADD CONSTRAINT [FK_BorrowRequests_Reader_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [Reader] ([ReaderId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Fines] ADD CONSTRAINT [FK_Fines_AspNetUsers_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Fines] ADD CONSTRAINT [FK_Fines_Reader_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [Reader] ([ReaderId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Loans] ADD CONSTRAINT [FK_Loans_AspNetUsers_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Loans] ADD CONSTRAINT [FK_Loans_AspNetUsers_StaffAccountId] FOREIGN KEY ([StaffAccountId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Loans] ADD CONSTRAINT [FK_Loans_Reader_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [Reader] ([ReaderId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Loans] ADD CONSTRAINT [FK_Loans_Staff_StaffId] FOREIGN KEY ([StaffId]) REFERENCES [Staff] ([StaffId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [ReaderFees] ADD CONSTRAINT [FK_ReaderFees_AspNetUsers_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [ReaderFees] ADD CONSTRAINT [FK_ReaderFees_Reader_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [Reader] ([ReaderId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Reservations] ADD CONSTRAINT [FK_Reservations_AspNetUsers_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Reservations] ADD CONSTRAINT [FK_Reservations_Reader_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [Reader] ([ReaderId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Reviews] ADD CONSTRAINT [FK_Reviews_AspNetUsers_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    ALTER TABLE [Reviews] ADD CONSTRAINT [FK_Reviews_Reader_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [Reader] ([ReaderId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125114723_AlignReaderStaffProfileColumns'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125114723_AlignReaderStaffProfileColumns', N'9.0.21');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125131045_AlignPolicyVersionWithPrd'
)
BEGIN
    ALTER TABLE [Loans] DROP CONSTRAINT [FK_Loans_Policies_PolicyVersionId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125131045_AlignPolicyVersionWithPrd'
)
BEGIN
    ALTER TABLE [Policies] DROP CONSTRAINT [PK_Policies];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125131045_AlignPolicyVersionWithPrd'
)
BEGIN
    EXEC sp_rename N'[Policies]', N'PolicyVersion', 'OBJECT';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125131045_AlignPolicyVersionWithPrd'
)
BEGIN
    EXEC sp_rename N'[PolicyVersion].[RenewalLimit]', N'MaxRenewals', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125131045_AlignPolicyVersionWithPrd'
)
BEGIN
    EXEC sp_rename N'[PolicyVersion].[LostFine]', N'LostFineRate', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125131045_AlignPolicyVersionWithPrd'
)
BEGIN
    EXEC sp_rename N'[PolicyVersion].[LoanLimit]', N'MaxLoans', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125131045_AlignPolicyVersionWithPrd'
)
BEGIN
    EXEC sp_rename N'[PolicyVersion].[HoldDays]', N'HoldHours', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125131045_AlignPolicyVersionWithPrd'
)
BEGIN
    UPDATE [PolicyVersion] SET [HoldHours] = [HoldHours] * 24;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125131045_AlignPolicyVersionWithPrd'
)
BEGIN
    EXEC sp_rename N'[PolicyVersion].[DamageFine]', N'DamagedFineRate', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125131045_AlignPolicyVersionWithPrd'
)
BEGIN
    EXEC sp_rename N'[PolicyVersion].[AnnualCardFee]', N'AnnualReaderFee', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125131045_AlignPolicyVersionWithPrd'
)
BEGIN
    ALTER TABLE [PolicyVersion] ADD CONSTRAINT [PK_PolicyVersion] PRIMARY KEY ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125131045_AlignPolicyVersionWithPrd'
)
BEGIN
    ALTER TABLE [Loans] ADD CONSTRAINT [FK_Loans_PolicyVersion_PolicyVersionId] FOREIGN KEY ([PolicyVersionId]) REFERENCES [PolicyVersion] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125131045_AlignPolicyVersionWithPrd'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125131045_AlignPolicyVersionWithPrd', N'9.0.21');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205113536_AddReaderFeePolicySnapshot'
)
BEGIN
    ALTER TABLE [ReaderFees] ADD [PolicyVersionId] int NOT NULL DEFAULT 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205113536_AddReaderFeePolicySnapshot'
)
BEGIN
    CREATE INDEX [IX_ReaderFees_PolicyVersionId] ON [ReaderFees] ([PolicyVersionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205113536_AddReaderFeePolicySnapshot'
)
BEGIN
    ALTER TABLE [ReaderFees] ADD CONSTRAINT [FK_ReaderFees_PolicyVersion_PolicyVersionId] FOREIGN KEY ([PolicyVersionId]) REFERENCES [PolicyVersion] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205113536_AddReaderFeePolicySnapshot'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205113536_AddReaderFeePolicySnapshot', N'9.0.21');
END;

COMMIT;
GO

