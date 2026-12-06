using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Library.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReaderFeePolicySnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PolicyVersionId",
                table: "ReaderFees",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateIndex(
                name: "IX_ReaderFees_PolicyVersionId",
                table: "ReaderFees",
                column: "PolicyVersionId");

            migrationBuilder.AddForeignKey(
                name: "FK_ReaderFees_PolicyVersion_PolicyVersionId",
                table: "ReaderFees",
                column: "PolicyVersionId",
                principalTable: "PolicyVersion",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ReaderFees_PolicyVersion_PolicyVersionId",
                table: "ReaderFees");

            migrationBuilder.DropIndex(
                name: "IX_ReaderFees_PolicyVersionId",
                table: "ReaderFees");

            migrationBuilder.DropColumn(
                name: "PolicyVersionId",
                table: "ReaderFees");
        }
    }
}
