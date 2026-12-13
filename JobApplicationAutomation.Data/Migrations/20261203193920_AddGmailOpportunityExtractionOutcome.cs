using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationAutomation.Data.Migrations;

/// <inheritdoc />
public partial class _20261203193920_AddGmailOpportunityExtractionOutcome : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "DateOpportunityExtractionProcessed",
            table: "GmailMessages",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "OpportunityExtractionStatus",
            table: "GmailMessages",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "NotProcessed");

        migrationBuilder.AddColumn<string>(
            name: "OpportunityExtractionSummary",
            table: "GmailMessages",
            type: "nvarchar(2000)",
            maxLength: 2000,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "DateOpportunityExtractionProcessed",
            table: "GmailMessages");

        migrationBuilder.DropColumn(
            name: "OpportunityExtractionStatus",
            table: "GmailMessages");

        migrationBuilder.DropColumn(
            name: "OpportunityExtractionSummary",
            table: "GmailMessages");
    }
}
