using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutomaticBrewingCoffee.Domain.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkflowExecutionAndUpdateSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Workflows",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Version",
                table: "Workflows",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WorkflowJson",
                table: "Workflows",
                type: "NVARCHAR(MAX)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WorkflowName",
                table: "Workflows",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WorkflowTemplatePath",
                table: "Workflows",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RequestJson",
                table: "Steps",
                type: "NVARCHAR(MAX)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "System",
                table: "Steps",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "arm");

            migrationBuilder.AddColumn<int>(
                name: "Timeout",
                table: "Steps",
                type: "int",
                nullable: false,
                defaultValue: 20);

            migrationBuilder.AddColumn<string>(
                name: "WorkflowExecutionId",
                table: "Orders",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WorkflowRunId",
                table: "Orders",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "WorkflowExecutions",
                columns: table => new
                {
                    ExecutionId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RunId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    WorkflowId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    OrderId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ProductId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    WorkflowName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    QueuedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StartedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FailedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ErrorMessage = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ResultsJson = table.Column<string>(type: "NVARCHAR(MAX)", nullable: true),
                    CallbackUrl = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CallbackSentDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CallbackSent = table.Column<bool>(type: "bit", nullable: false),
                    EstimatedTimeSeconds = table.Column<int>(type: "int", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowExecutions", x => x.ExecutionId);
                    table.ForeignKey(
                        name: "FK_WorkflowExecutions_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "OrderId");
                    table.ForeignKey(
                        name: "FK_WorkflowExecutions_Workflows_WorkflowId",
                        column: x => x.WorkflowId,
                        principalTable: "Workflows",
                        principalColumn: "WorkflowId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_WorkflowExecutionId",
                table: "Orders",
                column: "WorkflowExecutionId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowExecutions_OrderId",
                table: "WorkflowExecutions",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowExecutions_WorkflowId",
                table: "WorkflowExecutions",
                column: "WorkflowId");

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_WorkflowExecutions_WorkflowExecutionId",
                table: "Orders",
                column: "WorkflowExecutionId",
                principalTable: "WorkflowExecutions",
                principalColumn: "ExecutionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Orders_WorkflowExecutions_WorkflowExecutionId",
                table: "Orders");

            migrationBuilder.DropTable(
                name: "WorkflowExecutions");

            migrationBuilder.DropIndex(
                name: "IX_Orders_WorkflowExecutionId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Workflows");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Workflows");

            migrationBuilder.DropColumn(
                name: "WorkflowJson",
                table: "Workflows");

            migrationBuilder.DropColumn(
                name: "WorkflowName",
                table: "Workflows");

            migrationBuilder.DropColumn(
                name: "WorkflowTemplatePath",
                table: "Workflows");

            migrationBuilder.DropColumn(
                name: "RequestJson",
                table: "Steps");

            migrationBuilder.DropColumn(
                name: "System",
                table: "Steps");

            migrationBuilder.DropColumn(
                name: "Timeout",
                table: "Steps");

            migrationBuilder.DropColumn(
                name: "WorkflowExecutionId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "WorkflowRunId",
                table: "Orders");
        }
    }
}
