using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationAutomation.Data.Migrations;

/// <inheritdoc />
public partial class _20261129164235_AddJobPostingResearchFields : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ApplyUrl",
            table: "ExtractedJobOpportunities",
            type: "nvarchar(2000)",
            maxLength: 2000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<DateTime>(
            name: "DateResearched",
            table: "ExtractedJobOpportunities",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "FinalPostingUrl",
            table: "ExtractedJobOpportunities",
            type: "nvarchar(2000)",
            maxLength: 2000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "FullJobDescription",
            table: "ExtractedJobOpportunities",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "ResearchNotes",
            table: "ExtractedJobOpportunities",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "ResearchStatus",
            table: "ExtractedJobOpportunities",
            type: "nvarchar(50)",
            maxLength: 50,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ApplyUrl",
            table: "ExtractedJobOpportunities");

        migrationBuilder.DropColumn(
            name: "DateResearched",
            table: "ExtractedJobOpportunities");

        migrationBuilder.DropColumn(
            name: "FinalPostingUrl",
            table: "ExtractedJobOpportunities");

        migrationBuilder.DropColumn(
            name: "FullJobDescription",
            table: "ExtractedJobOpportunities");

        migrationBuilder.DropColumn(
            name: "ResearchNotes",
            table: "ExtractedJobOpportunities");

        migrationBuilder.DropColumn(
            name: "ResearchStatus",
            table: "ExtractedJobOpportunities");
    }
}
