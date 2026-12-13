using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationAutomation.Data.Migrations;

/// <inheritdoc />
public partial class _20261127224542_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "JobOpportunities",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                JobTitle = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                CompanyName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Location = table.Column<string>(type: "nvarchar(max)", nullable: false),
                EmploymentType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                WorkArrangement = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                SalaryRange = table.Column<string>(type: "nvarchar(max)", nullable: false),
                JobDescription = table.Column<string>(type: "nvarchar(max)", nullable: false),
                PostingUrl = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Source = table.Column<string>(type: "nvarchar(max)", nullable: false),
                SourceEmailId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                MatchScore = table.Column<int>(type: "int", nullable: true),
                AiEvaluation = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                DatePosted = table.Column<DateTime>(type: "datetime2", nullable: true),
                DateDiscovered = table.Column<DateTime>(type: "datetime2", nullable: false),
                DateReviewed = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_JobOpportunities", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "JobProfiles",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ProfileName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                FullName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Email = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                Phone = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Location = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ProfessionalSummary = table.Column<string>(type: "nvarchar(max)", nullable: false),
                TechnicalSkills = table.Column<string>(type: "nvarchar(max)", nullable: false),
                WorkHistory = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Education = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Certifications = table.Column<string>(type: "nvarchar(max)", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_JobProfiles", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "JobApplications",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                JobOpportunityId = table.Column<int>(type: "int", nullable: false),
                DateApplied = table.Column<DateTime>(type: "datetime2", nullable: true),
                ApplicationStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                ApplicationMethod = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ApplicationUrl = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ResumeVersion = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CoverLetter = table.Column<string>(type: "nvarchar(max)", nullable: false),
                RecruiterName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                RecruiterEmail = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                InterviewDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                InterviewNotes = table.Column<string>(type: "nvarchar(max)", nullable: false),
                FollowUpDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                Notes = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Outcome = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_JobApplications", x => x.Id);
                table.ForeignKey(
                    name: "FK_JobApplications_JobOpportunities_JobOpportunityId",
                    column: x => x.JobOpportunityId,
                    principalTable: "JobOpportunities",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_JobApplications_JobOpportunityId",
            table: "JobApplications",
            column: "JobOpportunityId");

        migrationBuilder.CreateIndex(
            name: "IX_JobOpportunities_SourceEmailId",
            table: "JobOpportunities",
            column: "SourceEmailId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "JobApplications");

        migrationBuilder.DropTable(
            name: "JobProfiles");

        migrationBuilder.DropTable(
            name: "JobOpportunities");
    }
}
