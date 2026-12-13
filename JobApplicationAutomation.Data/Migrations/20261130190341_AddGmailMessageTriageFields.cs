using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationAutomation.Data.Migrations;

/// <inheritdoc />
public partial class _20261130190341_AddGmailMessageTriageFields : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "DateTriaged",
            table: "GmailMessages",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "TriageConfidence",
            table: "GmailMessages",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "TriageStatus",
            table: "GmailMessages",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "Pending");

        migrationBuilder.AddColumn<string>(
            name: "TriageSummary",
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
            name: "DateTriaged",
            table: "GmailMessages");

        migrationBuilder.DropColumn(
            name: "TriageConfidence",
            table: "GmailMessages");

        migrationBuilder.DropColumn(
            name: "TriageStatus",
            table: "GmailMessages");

        migrationBuilder.DropColumn(
            name: "TriageSummary",
            table: "GmailMessages");
    }
}
