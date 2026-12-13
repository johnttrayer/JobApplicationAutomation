using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationAutomation.Data.Migrations;

/// <inheritdoc />
public partial class _20261129155635_AddProfessionalSkills : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ProfessionalSkills",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                JobProfileId = table.Column<int>(type: "int", nullable: false),
                SkillName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                ProficiencyLevel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                YearsOfExperience = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                LastUsed = table.Column<DateTime>(type: "datetime2", nullable: true),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                DisplayOrder = table.Column<int>(type: "int", nullable: false),
                CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProfessionalSkills", x => x.Id);
                table.ForeignKey(
                    name: "FK_ProfessionalSkills_JobProfiles_JobProfileId",
                    column: x => x.JobProfileId,
                    principalTable: "JobProfiles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ProfessionalSkills_JobProfileId",
            table: "ProfessionalSkills",
            column: "JobProfileId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ProfessionalSkills");
    }
}
