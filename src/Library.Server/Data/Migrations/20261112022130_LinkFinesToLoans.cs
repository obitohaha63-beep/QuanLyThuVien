using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Library.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class LinkFinesToLoans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Fines_LoanItemId",
                table: "Fines",
                column: "LoanItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_Fines_LoanItems_LoanItemId",
                table: "Fines",
                column: "LoanItemId",
                principalTable: "LoanItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Fines_LoanItems_LoanItemId",
                table: "Fines");

            migrationBuilder.DropIndex(
                name: "IX_Fines_LoanItemId",
                table: "Fines");
        }
    }
}
