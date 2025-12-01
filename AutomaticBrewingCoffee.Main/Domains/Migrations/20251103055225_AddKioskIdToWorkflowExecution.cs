using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutomaticBrewingCoffee.Domain.Migrations
{
    /// <inheritdoc />
    public partial class AddKioskIdToWorkflowExecution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "KioskId",
                table: "WorkflowExecutions",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowExecutions_KioskId",
                table: "WorkflowExecutions",
                column: "KioskId");

            migrationBuilder.AddForeignKey(
                name: "FK_WorkflowExecutions_Kiosks_KioskId",
                table: "WorkflowExecutions",
                column: "KioskId",
                principalTable: "Kiosks",
                principalColumn: "KioskId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WorkflowExecutions_Kiosks_KioskId",
                table: "WorkflowExecutions");

            migrationBuilder.DropIndex(
                name: "IX_WorkflowExecutions_KioskId",
                table: "WorkflowExecutions");

            migrationBuilder.DropColumn(
                name: "KioskId",
                table: "WorkflowExecutions");
        }
    }
}
