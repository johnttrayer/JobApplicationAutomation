using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationAutomation.Data.Migrations;

/// <inheritdoc />
public partial class _20261130183152_RemoveOversizedExtractedOpportunityIndex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_ExtractedJobOpportunities_PostingUrl_JobTitle_CompanyName",
            table: "ExtractedJobOpportunities");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_ExtractedJobOpportunities_PostingUrl_JobTitle_CompanyName",
            table: "ExtractedJobOpportunities",
            columns: new[] { "PostingUrl", "JobTitle", "CompanyName" });
    }
}
