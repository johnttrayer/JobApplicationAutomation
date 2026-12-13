using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationAutomation.Data.Migrations;

/// <inheritdoc />
public partial class _20261129144313_AddProfessionalExperience : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ProfessionalExperiences",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                JobProfileId = table.Column<int>(type: "int", nullable: false),
                Employer = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                JobTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Location = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                StartDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                EndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                IsCurrentPosition = table.Column<bool>(type: "bit", nullable: false),
                EmploymentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Responsibilities = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Accomplishments = table.Column<string>(type: "nvarchar(max)", nullable: false),
                TechnologiesUsed = table.Column<string>(type: "nvarchar(max)", nullable: false),
                DisplayOrder = table.Column<int>(type: "int", nullable: false),
                CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProfessionalExperiences", x => x.Id);
                table.ForeignKey(
                    name: "FK_ProfessionalExperiences_JobProfiles_JobProfileId",
                    column: x => x.JobProfileId,
                    principalTable: "JobProfiles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ProfessionalExperiences_JobProfileId",
            table: "ProfessionalExperiences",
            column: "JobProfileId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ProfessionalExperiences");
    }
}
