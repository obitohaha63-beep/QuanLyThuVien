using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Library.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueIndexToFine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Fines_LoanItemId",
                table: "Fines");

            migrationBuilder.AlterColumn<string>(
                name: "Type",
                table: "Fines",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_Fines_LoanItemId_Type",
                table: "Fines",
                columns: new[] { "LoanItemId", "Type" },
                unique: true,
                filter: "[LoanItemId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Fines_LoanItemId_Type",
                table: "Fines");

            migrationBuilder.AlterColumn<string>(
                name: "Type",
                table: "Fines",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.CreateIndex(
                name: "IX_Fines_LoanItemId",
                table: "Fines",
                column: "LoanItemId");
        }
    }
}
