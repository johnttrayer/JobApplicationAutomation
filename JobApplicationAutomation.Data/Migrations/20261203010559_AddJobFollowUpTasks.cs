using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationAutomation.Data.Migrations;

/// <inheritdoc />
public partial class _20261203010559_AddJobFollowUpTasks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "JobFollowUpTasks",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                JobApplicationId = table.Column<int>(type: "int", nullable: false),
                TaskTitle = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                TaskType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                DueDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                Priority = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Normal"),
                Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "Pending"),
                Notes = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                CompletedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_JobFollowUpTasks", x => x.Id);
                table.ForeignKey(
                    name: "FK_JobFollowUpTasks_JobApplications_JobApplicationId",
                    column: x => x.JobApplicationId,
                    principalTable: "JobApplications",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_JobFollowUpTasks_DueDate",
            table: "JobFollowUpTasks",
            column: "DueDate");

        migrationBuilder.CreateIndex(
            name: "IX_JobFollowUpTasks_JobApplicationId",
            table: "JobFollowUpTasks",
            column: "JobApplicationId");

        migrationBuilder.CreateIndex(
            name: "IX_JobFollowUpTasks_Status",
            table: "JobFollowUpTasks",
            column: "Status");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "JobFollowUpTasks");
    }
}
