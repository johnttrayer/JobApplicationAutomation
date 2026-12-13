using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationAutomation.Data.Migrations;

/// <inheritdoc />
public partial class _20261202213124_AddApplicationDecisionFieldsToExtractedJobOpportunities : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ApplicationDecision",
            table: "ExtractedJobOpportunities",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<DateTime>(
            name: "DateDecisionMade",
            table: "ExtractedJobOpportunities",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "DecisionRationale",
            table: "ExtractedJobOpportunities",
            type: "nvarchar(2000)",
            maxLength: 2000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "RecommendedNextAction",
            table: "ExtractedJobOpportunities",
            type: "nvarchar(2000)",
            maxLength: 2000,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ApplicationDecision",
            table: "ExtractedJobOpportunities");

        migrationBuilder.DropColumn(
            name: "DateDecisionMade",
            table: "ExtractedJobOpportunities");

        migrationBuilder.DropColumn(
            name: "DecisionRationale",
            table: "ExtractedJobOpportunities");

        migrationBuilder.DropColumn(
            name: "RecommendedNextAction",
            table: "ExtractedJobOpportunities");
    }
}
