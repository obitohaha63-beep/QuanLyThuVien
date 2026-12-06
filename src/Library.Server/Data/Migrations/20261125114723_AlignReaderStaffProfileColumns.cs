using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Library.Server.Data.Migrations;

/// <summary>Renames profile GUID columns to the names used in the PRD while retaining account links.</summary>
public partial class AlignReaderStaffProfileColumns : Migration
{
    /// <summary>Renames columns without dropping existing account IDs or profile GUIDs.</summary>
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey("FK_BorrowRequests_AspNetUsers_ReaderId", "BorrowRequests");
        migrationBuilder.DropForeignKey("FK_BorrowRequests_Reader_ReaderProfileId", "BorrowRequests");
        migrationBuilder.DropForeignKey("FK_Fines_AspNetUsers_ReaderId", "Fines");
        migrationBuilder.DropForeignKey("FK_Fines_Reader_ReaderProfileId", "Fines");
        migrationBuilder.DropForeignKey("FK_Loans_AspNetUsers_ReaderId", "Loans");
        migrationBuilder.DropForeignKey("FK_Loans_AspNetUsers_StaffId", "Loans");
        migrationBuilder.DropForeignKey("FK_Loans_Reader_ReaderProfileId", "Loans");
        migrationBuilder.DropForeignKey("FK_Loans_Staff_StaffProfileId", "Loans");
        migrationBuilder.DropForeignKey("FK_ReaderFees_AspNetUsers_ReaderId", "ReaderFees");
        migrationBuilder.DropForeignKey("FK_ReaderFees_Reader_ReaderProfileId", "ReaderFees");
        migrationBuilder.DropForeignKey("FK_Reservations_AspNetUsers_ReaderId", "Reservations");
        migrationBuilder.DropForeignKey("FK_Reservations_Reader_ReaderProfileId", "Reservations");
        migrationBuilder.DropForeignKey("FK_Reviews_AspNetUsers_ReaderId", "Reviews");
        migrationBuilder.DropForeignKey("FK_Reviews_Reader_ReaderProfileId", "Reviews");

        migrationBuilder.DropIndex("IX_BorrowRequests_ReaderId", "BorrowRequests");
        migrationBuilder.DropIndex("IX_BorrowRequests_ReaderProfileId", "BorrowRequests");
        migrationBuilder.DropIndex("IX_Fines_ReaderId", "Fines");
        migrationBuilder.DropIndex("IX_Fines_ReaderProfileId", "Fines");
        migrationBuilder.DropIndex("IX_Loans_ReaderId", "Loans");
        // The initial schema indexes StaffId through the composite idempotency key,
        // so this standalone index is not present until the profile column is renamed.
        migrationBuilder.DropIndex("IX_Loans_ReaderProfileId", "Loans");
        migrationBuilder.DropIndex("IX_Loans_StaffProfileId", "Loans");
        migrationBuilder.DropIndex("IX_Loans_StaffId_RequestKey", "Loans");
        migrationBuilder.DropIndex("IX_ReaderFees_ReaderProfileId", "ReaderFees");
        migrationBuilder.DropIndex("IX_ReaderFees_ReaderId_StartYear_Years", "ReaderFees");
        migrationBuilder.DropIndex("IX_Reservations_ReaderId_BookId_Status", "Reservations");
        migrationBuilder.DropIndex("IX_Reservations_ReaderProfileId", "Reservations");
        migrationBuilder.DropIndex("IX_Reviews_ReaderId_BookId", "Reviews");
        migrationBuilder.DropIndex("IX_Reviews_ReaderProfileId", "Reviews");

        migrationBuilder.RenameColumn("Id", "Reader", "ReaderId");
        migrationBuilder.RenameColumn("Id", "Staff", "StaffId");

        migrationBuilder.RenameColumn("ReaderId", "BorrowRequests", "AccountId");
        migrationBuilder.RenameColumn("ReaderProfileId", "BorrowRequests", "ReaderId");
        migrationBuilder.RenameColumn("ReaderId", "Fines", "AccountId");
        migrationBuilder.RenameColumn("ReaderProfileId", "Fines", "ReaderId");
        migrationBuilder.RenameColumn("ReaderId", "Loans", "AccountId");
        migrationBuilder.RenameColumn("ReaderProfileId", "Loans", "ReaderId");
        migrationBuilder.RenameColumn("StaffId", "Loans", "StaffAccountId");
        migrationBuilder.RenameColumn("StaffProfileId", "Loans", "StaffId");
        migrationBuilder.RenameColumn("ReaderId", "ReaderFees", "AccountId");
        migrationBuilder.RenameColumn("ReaderProfileId", "ReaderFees", "ReaderId");
        migrationBuilder.RenameColumn("ReaderId", "Reservations", "AccountId");
        migrationBuilder.RenameColumn("ReaderProfileId", "Reservations", "ReaderId");
        migrationBuilder.RenameColumn("ReaderId", "Reviews", "AccountId");
        migrationBuilder.RenameColumn("ReaderProfileId", "Reviews", "ReaderId");

        migrationBuilder.CreateIndex("IX_BorrowRequests_AccountId", "BorrowRequests", "AccountId");
        migrationBuilder.CreateIndex("IX_BorrowRequests_ReaderId", "BorrowRequests", "ReaderId");
        migrationBuilder.CreateIndex("IX_Fines_AccountId", "Fines", "AccountId");
        migrationBuilder.CreateIndex("IX_Fines_ReaderId", "Fines", "ReaderId");
        migrationBuilder.CreateIndex("IX_Loans_AccountId", "Loans", "AccountId");
        migrationBuilder.CreateIndex("IX_Loans_ReaderId", "Loans", "ReaderId");
        migrationBuilder.CreateIndex("IX_Loans_StaffAccountId_RequestKey", "Loans", new[] { "StaffAccountId", "RequestKey" }, unique: true);
        migrationBuilder.CreateIndex("IX_Loans_StaffId", "Loans", "StaffId");
        migrationBuilder.CreateIndex("IX_ReaderFees_AccountId_StartYear_Years", "ReaderFees", new[] { "AccountId", "StartYear", "Years" }, unique: true);
        migrationBuilder.CreateIndex("IX_ReaderFees_ReaderId_StartYear_Years", "ReaderFees", new[] { "ReaderId", "StartYear", "Years" }, unique: true);
        migrationBuilder.CreateIndex("IX_Reservations_AccountId_BookId_Status", "Reservations", new[] { "AccountId", "BookId", "Status" });
        migrationBuilder.CreateIndex("IX_Reservations_ReaderId", "Reservations", "ReaderId");
        migrationBuilder.CreateIndex("IX_Reviews_AccountId_BookId", "Reviews", new[] { "AccountId", "BookId" }, unique: true);
        migrationBuilder.CreateIndex("IX_Reviews_ReaderId_BookId", "Reviews", new[] { "ReaderId", "BookId" }, unique: true);

        migrationBuilder.AddForeignKey(name: "FK_BorrowRequests_AspNetUsers_AccountId", table: "BorrowRequests", column: "AccountId", principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_BorrowRequests_Reader_ReaderId", table: "BorrowRequests", column: "ReaderId", principalTable: "Reader", principalColumn: "ReaderId", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Fines_AspNetUsers_AccountId", table: "Fines", column: "AccountId", principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Fines_Reader_ReaderId", table: "Fines", column: "ReaderId", principalTable: "Reader", principalColumn: "ReaderId", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Loans_AspNetUsers_AccountId", table: "Loans", column: "AccountId", principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Loans_AspNetUsers_StaffAccountId", table: "Loans", column: "StaffAccountId", principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Loans_Reader_ReaderId", table: "Loans", column: "ReaderId", principalTable: "Reader", principalColumn: "ReaderId", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Loans_Staff_StaffId", table: "Loans", column: "StaffId", principalTable: "Staff", principalColumn: "StaffId", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_ReaderFees_AspNetUsers_AccountId", table: "ReaderFees", column: "AccountId", principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_ReaderFees_Reader_ReaderId", table: "ReaderFees", column: "ReaderId", principalTable: "Reader", principalColumn: "ReaderId", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Reservations_AspNetUsers_AccountId", table: "Reservations", column: "AccountId", principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Reservations_Reader_ReaderId", table: "Reservations", column: "ReaderId", principalTable: "Reader", principalColumn: "ReaderId", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Reviews_AspNetUsers_AccountId", table: "Reviews", column: "AccountId", principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Reviews_Reader_ReaderId", table: "Reviews", column: "ReaderId", principalTable: "Reader", principalColumn: "ReaderId", onDelete: ReferentialAction.Restrict);
    }

    /// <summary>Restores the previous column names while retaining the GUID and account values.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey("FK_BorrowRequests_AspNetUsers_AccountId", "BorrowRequests");
        migrationBuilder.DropForeignKey("FK_BorrowRequests_Reader_ReaderId", "BorrowRequests");
        migrationBuilder.DropForeignKey("FK_Fines_AspNetUsers_AccountId", "Fines");
        migrationBuilder.DropForeignKey("FK_Fines_Reader_ReaderId", "Fines");
        migrationBuilder.DropForeignKey("FK_Loans_AspNetUsers_AccountId", "Loans");
        migrationBuilder.DropForeignKey("FK_Loans_AspNetUsers_StaffAccountId", "Loans");
        migrationBuilder.DropForeignKey("FK_Loans_Reader_ReaderId", "Loans");
        migrationBuilder.DropForeignKey("FK_Loans_Staff_StaffId", "Loans");
        migrationBuilder.DropForeignKey("FK_ReaderFees_AspNetUsers_AccountId", "ReaderFees");
        migrationBuilder.DropForeignKey("FK_ReaderFees_Reader_ReaderId", "ReaderFees");
        migrationBuilder.DropForeignKey("FK_Reservations_AspNetUsers_AccountId", "Reservations");
        migrationBuilder.DropForeignKey("FK_Reservations_Reader_ReaderId", "Reservations");
        migrationBuilder.DropForeignKey("FK_Reviews_AspNetUsers_AccountId", "Reviews");
        migrationBuilder.DropForeignKey("FK_Reviews_Reader_ReaderId", "Reviews");

        migrationBuilder.DropIndex("IX_BorrowRequests_AccountId", "BorrowRequests");
        migrationBuilder.DropIndex("IX_BorrowRequests_ReaderId", "BorrowRequests");
        migrationBuilder.DropIndex("IX_Fines_AccountId", "Fines");
        migrationBuilder.DropIndex("IX_Fines_ReaderId", "Fines");
        migrationBuilder.DropIndex("IX_Loans_AccountId", "Loans");
        migrationBuilder.DropIndex("IX_Loans_ReaderId", "Loans");
        migrationBuilder.DropIndex("IX_Loans_StaffAccountId_RequestKey", "Loans");
        migrationBuilder.DropIndex("IX_Loans_StaffId", "Loans");
        migrationBuilder.DropIndex("IX_ReaderFees_AccountId_StartYear_Years", "ReaderFees");
        migrationBuilder.DropIndex("IX_ReaderFees_ReaderId_StartYear_Years", "ReaderFees");
        migrationBuilder.DropIndex("IX_Reservations_AccountId_BookId_Status", "Reservations");
        migrationBuilder.DropIndex("IX_Reservations_ReaderId", "Reservations");
        migrationBuilder.DropIndex("IX_Reviews_AccountId_BookId", "Reviews");
        migrationBuilder.DropIndex("IX_Reviews_ReaderId_BookId", "Reviews");

        migrationBuilder.RenameColumn("ReaderId", "Reader", "Id");
        migrationBuilder.RenameColumn("StaffId", "Staff", "Id");
        migrationBuilder.RenameColumn("ReaderId", "BorrowRequests", "ReaderProfileId");
        migrationBuilder.RenameColumn("AccountId", "BorrowRequests", "ReaderId");
        migrationBuilder.RenameColumn("ReaderId", "Fines", "ReaderProfileId");
        migrationBuilder.RenameColumn("AccountId", "Fines", "ReaderId");
        migrationBuilder.RenameColumn("ReaderId", "Loans", "ReaderProfileId");
        migrationBuilder.RenameColumn("AccountId", "Loans", "ReaderId");
        migrationBuilder.RenameColumn("StaffId", "Loans", "StaffProfileId");
        migrationBuilder.RenameColumn("StaffAccountId", "Loans", "StaffId");
        migrationBuilder.RenameColumn("ReaderId", "ReaderFees", "ReaderProfileId");
        migrationBuilder.RenameColumn("AccountId", "ReaderFees", "ReaderId");
        migrationBuilder.RenameColumn("ReaderId", "Reservations", "ReaderProfileId");
        migrationBuilder.RenameColumn("AccountId", "Reservations", "ReaderId");
        migrationBuilder.RenameColumn("ReaderId", "Reviews", "ReaderProfileId");
        migrationBuilder.RenameColumn("AccountId", "Reviews", "ReaderId");

        migrationBuilder.CreateIndex("IX_BorrowRequests_ReaderId", "BorrowRequests", "ReaderId");
        migrationBuilder.CreateIndex("IX_BorrowRequests_ReaderProfileId", "BorrowRequests", "ReaderProfileId");
        migrationBuilder.CreateIndex("IX_Fines_ReaderId", "Fines", "ReaderId");
        migrationBuilder.CreateIndex("IX_Fines_ReaderProfileId", "Fines", "ReaderProfileId");
        migrationBuilder.CreateIndex("IX_Loans_ReaderId", "Loans", "ReaderId");
        migrationBuilder.CreateIndex("IX_Loans_StaffId", "Loans", "StaffId");
        migrationBuilder.CreateIndex("IX_Loans_ReaderProfileId", "Loans", "ReaderProfileId");
        migrationBuilder.CreateIndex("IX_Loans_StaffProfileId", "Loans", "StaffProfileId");
        migrationBuilder.CreateIndex("IX_Loans_StaffId_RequestKey", "Loans", new[] { "StaffId", "RequestKey" }, unique: true);
        migrationBuilder.CreateIndex("IX_ReaderFees_ReaderProfileId", "ReaderFees", "ReaderProfileId");
        migrationBuilder.CreateIndex("IX_ReaderFees_ReaderId_StartYear_Years", "ReaderFees", new[] { "ReaderId", "StartYear", "Years" }, unique: true);
        migrationBuilder.CreateIndex("IX_Reservations_ReaderId_BookId_Status", "Reservations", new[] { "ReaderId", "BookId", "Status" });
        migrationBuilder.CreateIndex("IX_Reservations_ReaderProfileId", "Reservations", "ReaderProfileId");
        migrationBuilder.CreateIndex("IX_Reviews_ReaderId_BookId", "Reviews", new[] { "ReaderId", "BookId" }, unique: true);
        migrationBuilder.CreateIndex("IX_Reviews_ReaderProfileId", "Reviews", "ReaderProfileId");

        migrationBuilder.AddForeignKey(name: "FK_BorrowRequests_AspNetUsers_ReaderId", table: "BorrowRequests", column: "ReaderId", principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_BorrowRequests_Reader_ReaderProfileId", table: "BorrowRequests", column: "ReaderProfileId", principalTable: "Reader", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Fines_AspNetUsers_ReaderId", table: "Fines", column: "ReaderId", principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Fines_Reader_ReaderProfileId", table: "Fines", column: "ReaderProfileId", principalTable: "Reader", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Loans_AspNetUsers_ReaderId", table: "Loans", column: "ReaderId", principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Loans_AspNetUsers_StaffId", table: "Loans", column: "StaffId", principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Loans_Reader_ReaderProfileId", table: "Loans", column: "ReaderProfileId", principalTable: "Reader", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Loans_Staff_StaffProfileId", table: "Loans", column: "StaffProfileId", principalTable: "Staff", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_ReaderFees_AspNetUsers_ReaderId", table: "ReaderFees", column: "ReaderId", principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_ReaderFees_Reader_ReaderProfileId", table: "ReaderFees", column: "ReaderProfileId", principalTable: "Reader", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Reservations_AspNetUsers_ReaderId", table: "Reservations", column: "ReaderId", principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Reservations_Reader_ReaderProfileId", table: "Reservations", column: "ReaderProfileId", principalTable: "Reader", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Reviews_AspNetUsers_ReaderId", table: "Reviews", column: "ReaderId", principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_Reviews_Reader_ReaderProfileId", table: "Reviews", column: "ReaderProfileId", principalTable: "Reader", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
    }
}
