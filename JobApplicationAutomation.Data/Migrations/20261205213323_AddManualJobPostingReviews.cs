using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationAutomation.Data.Migrations;

/// <inheritdoc />
public partial class _20261205213323_AddManualJobPostingReviews : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ManualJobPostingReviews",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ExtractedJobOpportunityId = table.Column<int>(type: "int", nullable: false),
                SourceUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                RawPostingContent = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ExtractedDataJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ComparisonJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                OriginalJobTitle = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                OriginalCompanyName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                ExtractedJobTitle = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                ExtractedCompanyName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                MatchStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Decision = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                AppliedValuesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                DecidedUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ManualJobPostingReviews", x => x.Id);
                table.ForeignKey(
                    name: "FK_ManualJobPostingReviews_ExtractedJobOpportunities_ExtractedJobOpportunityId",
                    column: x => x.ExtractedJobOpportunityId,
                    principalTable: "ExtractedJobOpportunities",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ManualJobPostingReviews_Decision",
            table: "ManualJobPostingReviews",
            column: "Decision");

        migrationBuilder.CreateIndex(
            name: "IX_ManualJobPostingReviews_ExtractedJobOpportunityId",
            table: "ManualJobPostingReviews",
            column: "ExtractedJobOpportunityId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ManualJobPostingReviews");
    }
}
