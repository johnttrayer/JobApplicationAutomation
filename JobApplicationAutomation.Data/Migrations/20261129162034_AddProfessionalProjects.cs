using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationAutomation.Data.Migrations;

/// <inheritdoc />
public partial class _20261129162034_AddProfessionalProjects : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ProfessionalProjects",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                JobProfileId = table.Column<int>(type: "int", nullable: false),
                ProjectName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                Role = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                StartDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                EndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Responsibilities = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Accomplishments = table.Column<string>(type: "nvarchar(max)", nullable: false),
                TechnologiesUsed = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ProjectUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                DisplayOrder = table.Column<int>(type: "int", nullable: false),
                CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProfessionalProjects", x => x.Id);
                table.ForeignKey(
                    name: "FK_ProfessionalProjects_JobProfiles_JobProfileId",
                    column: x => x.JobProfileId,
                    principalTable: "JobProfiles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ProfessionalProjects_JobProfileId",
            table: "ProfessionalProjects",
            column: "JobProfileId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ProfessionalProjects");
    }
}
