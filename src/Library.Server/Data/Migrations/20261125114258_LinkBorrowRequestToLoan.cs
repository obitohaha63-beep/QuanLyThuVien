using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Library.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class LinkBorrowRequestToLoan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LoanId",
                table: "BorrowRequests",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BorrowRequests_LoanId",
                table: "BorrowRequests",
                column: "LoanId");

            migrationBuilder.AddForeignKey(
                name: "FK_BorrowRequests_Loans_LoanId",
                table: "BorrowRequests",
                column: "LoanId",
                principalTable: "Loans",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BorrowRequests_Loans_LoanId",
                table: "BorrowRequests");

            migrationBuilder.DropIndex(
                name: "IX_BorrowRequests_LoanId",
                table: "BorrowRequests");

            migrationBuilder.DropColumn(
                name: "LoanId",
                table: "BorrowRequests");
        }
    }
}
