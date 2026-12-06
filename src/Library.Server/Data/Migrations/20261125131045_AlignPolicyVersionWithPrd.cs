using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Library.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AlignPolicyVersionWithPrd : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Loans_Policies_PolicyVersionId",
                table: "Loans");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Policies",
                table: "Policies");

            migrationBuilder.RenameTable(
                name: "Policies",
                newName: "PolicyVersion");

            migrationBuilder.RenameColumn(
                name: "RenewalLimit",
                table: "PolicyVersion",
                newName: "MaxRenewals");

            migrationBuilder.RenameColumn(
                name: "LostFine",
                table: "PolicyVersion",
                newName: "LostFineRate");

            migrationBuilder.RenameColumn(
                name: "LoanLimit",
                table: "PolicyVersion",
                newName: "MaxLoans");

            migrationBuilder.RenameColumn(
                name: "HoldDays",
                table: "PolicyVersion",
                newName: "HoldHours");

            // Existing values were stored in days; convert them to hours (3 days becomes 72 hours).
            migrationBuilder.Sql("UPDATE [PolicyVersion] SET [HoldHours] = [HoldHours] * 24;");

            migrationBuilder.RenameColumn(
                name: "DamageFine",
                table: "PolicyVersion",
                newName: "DamagedFineRate");

            migrationBuilder.RenameColumn(
                name: "AnnualCardFee",
                table: "PolicyVersion",
                newName: "AnnualReaderFee");

            migrationBuilder.AddPrimaryKey(
                name: "PK_PolicyVersion",
                table: "PolicyVersion",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Loans_PolicyVersion_PolicyVersionId",
                table: "Loans",
                column: "PolicyVersionId",
                principalTable: "PolicyVersion",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Loans_PolicyVersion_PolicyVersionId",
                table: "Loans");

            migrationBuilder.DropPrimaryKey(
                name: "PK_PolicyVersion",
                table: "PolicyVersion");

            migrationBuilder.RenameTable(
                name: "PolicyVersion",
                newName: "Policies");

            migrationBuilder.RenameColumn(
                name: "MaxRenewals",
                table: "Policies",
                newName: "RenewalLimit");

            migrationBuilder.RenameColumn(
                name: "MaxLoans",
                table: "Policies",
                newName: "LoanLimit");

            migrationBuilder.RenameColumn(
                name: "LostFineRate",
                table: "Policies",
                newName: "LostFine");

            migrationBuilder.RenameColumn(
                name: "HoldHours",
                table: "Policies",
                newName: "HoldDays");

            // The previous schema stored whole days, so round up when reverting a shorter hold window.
            migrationBuilder.Sql("UPDATE [Policies] SET [HoldDays] = CEILING([HoldDays] / 24.0);");

            migrationBuilder.RenameColumn(
                name: "DamagedFineRate",
                table: "Policies",
                newName: "DamageFine");

            migrationBuilder.RenameColumn(
                name: "AnnualReaderFee",
                table: "Policies",
                newName: "AnnualCardFee");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Policies",
                table: "Policies",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Loans_Policies_PolicyVersionId",
                table: "Loans",
                column: "PolicyVersionId",
                principalTable: "Policies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
