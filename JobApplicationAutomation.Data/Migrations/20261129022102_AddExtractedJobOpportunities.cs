using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationAutomation.Data.Migrations;

/// <inheritdoc />
public partial class _20261129022102_AddExtractedJobOpportunities : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ExtractedJobOpportunities",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                JobTitle = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                CompanyName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Location = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                EmploymentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                WorkArrangement = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                SalaryRange = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                JobDescription = table.Column<string>(type: "nvarchar(max)", nullable: false),
                PostingUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                Source = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                SourceEmailId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                ExtractionConfidence = table.Column<int>(type: "int", nullable: true),
                AiEvaluation = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ExtractionStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                ReviewNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                DateExtracted = table.Column<DateTime>(type: "datetime2", nullable: false),
                DateReviewed = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExtractedJobOpportunities", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ExtractedJobOpportunities_PostingUrl_JobTitle_CompanyName",
            table: "ExtractedJobOpportunities",
            columns: new[] { "PostingUrl", "JobTitle", "CompanyName" });

        migrationBuilder.CreateIndex(
            name: "IX_ExtractedJobOpportunities_SourceEmailId",
            table: "ExtractedJobOpportunities",
            column: "SourceEmailId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ExtractedJobOpportunities");
    }
}
