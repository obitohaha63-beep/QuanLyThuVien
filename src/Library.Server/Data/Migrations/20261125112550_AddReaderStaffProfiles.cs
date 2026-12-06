using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Library.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReaderStaffProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ReaderProfileId",
                table: "Reviews",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "ReaderProfileId",
                table: "Reservations",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "ReaderProfileId",
                table: "ReaderFees",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<DateTime>(
                name: "ClosedAt",
                table: "Loans",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReaderProfileId",
                table: "Loans",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "StaffProfileId",
                table: "Loans",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Loans",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "ReaderProfileId",
                table: "Fines",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "ReaderProfileId",
                table: "BorrowRequests",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "Reader",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CardCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    CardExpiry = table.Column<DateOnly>(type: "date", nullable: true),
                    CardStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reader", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Reader_AspNetUsers_AccountId",
                        column: x => x.AccountId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Staff",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Position = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Staff", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Staff_AspNetUsers_AccountId",
                        column: x => x.AccountId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Backfill profile rows before applying the new GUID foreign keys.
            migrationBuilder.Sql(@"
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
");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_ReaderProfileId",
                table: "Reviews",
                column: "ReaderProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_ReaderProfileId",
                table: "Reservations",
                column: "ReaderProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_ReaderFees_ReaderProfileId",
                table: "ReaderFees",
                column: "ReaderProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_ReaderProfileId",
                table: "Loans",
                column: "ReaderProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_StaffProfileId",
                table: "Loans",
                column: "StaffProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Fines_ReaderProfileId",
                table: "Fines",
                column: "ReaderProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_BorrowRequests_ReaderProfileId",
                table: "BorrowRequests",
                column: "ReaderProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Reader_AccountId",
                table: "Reader",
                column: "AccountId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reader_CardCode",
                table: "Reader",
                column: "CardCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reader_Email",
                table: "Reader",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Staff_AccountId",
                table: "Staff",
                column: "AccountId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_BorrowRequests_Reader_ReaderProfileId",
                table: "BorrowRequests",
                column: "ReaderProfileId",
                principalTable: "Reader",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Fines_Reader_ReaderProfileId",
                table: "Fines",
                column: "ReaderProfileId",
                principalTable: "Reader",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Loans_Reader_ReaderProfileId",
                table: "Loans",
                column: "ReaderProfileId",
                principalTable: "Reader",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Loans_Staff_StaffProfileId",
                table: "Loans",
                column: "StaffProfileId",
                principalTable: "Staff",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ReaderFees_Reader_ReaderProfileId",
                table: "ReaderFees",
                column: "ReaderProfileId",
                principalTable: "Reader",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Reservations_Reader_ReaderProfileId",
                table: "Reservations",
                column: "ReaderProfileId",
                principalTable: "Reader",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Reviews_Reader_ReaderProfileId",
                table: "Reviews",
                column: "ReaderProfileId",
                principalTable: "Reader",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BorrowRequests_Reader_ReaderProfileId",
                table: "BorrowRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_Fines_Reader_ReaderProfileId",
                table: "Fines");

            migrationBuilder.DropForeignKey(
                name: "FK_Loans_Reader_ReaderProfileId",
                table: "Loans");

            migrationBuilder.DropForeignKey(
                name: "FK_Loans_Staff_StaffProfileId",
                table: "Loans");

            migrationBuilder.DropForeignKey(
                name: "FK_ReaderFees_Reader_ReaderProfileId",
                table: "ReaderFees");

            migrationBuilder.DropForeignKey(
                name: "FK_Reservations_Reader_ReaderProfileId",
                table: "Reservations");

            migrationBuilder.DropForeignKey(
                name: "FK_Reviews_Reader_ReaderProfileId",
                table: "Reviews");

            migrationBuilder.DropTable(
                name: "Reader");

            migrationBuilder.DropTable(
                name: "Staff");

            migrationBuilder.DropIndex(
                name: "IX_Reviews_ReaderProfileId",
                table: "Reviews");

            migrationBuilder.DropIndex(
                name: "IX_Reservations_ReaderProfileId",
                table: "Reservations");

            migrationBuilder.DropIndex(
                name: "IX_ReaderFees_ReaderProfileId",
                table: "ReaderFees");

            migrationBuilder.DropIndex(
                name: "IX_Loans_ReaderProfileId",
                table: "Loans");

            migrationBuilder.DropIndex(
                name: "IX_Loans_StaffProfileId",
                table: "Loans");

            migrationBuilder.DropIndex(
                name: "IX_Fines_ReaderProfileId",
                table: "Fines");

            migrationBuilder.DropIndex(
                name: "IX_BorrowRequests_ReaderProfileId",
                table: "BorrowRequests");

            migrationBuilder.DropColumn(
                name: "ReaderProfileId",
                table: "Reviews");

            migrationBuilder.DropColumn(
                name: "ReaderProfileId",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "ReaderProfileId",
                table: "ReaderFees");

            migrationBuilder.DropColumn(
                name: "ClosedAt",
                table: "Loans");

            migrationBuilder.DropColumn(
                name: "ReaderProfileId",
                table: "Loans");

            migrationBuilder.DropColumn(
                name: "StaffProfileId",
                table: "Loans");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Loans");

            migrationBuilder.DropColumn(
                name: "ReaderProfileId",
                table: "Fines");

            migrationBuilder.DropColumn(
                name: "ReaderProfileId",
                table: "BorrowRequests");
        }
    }
}
