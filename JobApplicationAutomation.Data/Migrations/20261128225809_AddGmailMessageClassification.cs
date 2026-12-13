using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationAutomation.Data.Migrations;

/// <inheritdoc />
public partial class _20261128225809_AddGmailMessageClassification : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AiEvaluation",
            table: "GmailMessages",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<int>(
            name: "ClassificationConfidence",
            table: "GmailMessages",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ClassificationSummary",
            table: "GmailMessages",
            type: "nvarchar(2000)",
            maxLength: 2000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<DateTime>(
            name: "DateProcessed",
            table: "GmailMessages",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsRelevant",
            table: "GmailMessages",
            type: "bit",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "MessageCategory",
            table: "GmailMessages",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AiEvaluation",
            table: "GmailMessages");

        migrationBuilder.DropColumn(
            name: "ClassificationConfidence",
            table: "GmailMessages");

        migrationBuilder.DropColumn(
            name: "ClassificationSummary",
            table: "GmailMessages");

        migrationBuilder.DropColumn(
            name: "DateProcessed",
            table: "GmailMessages");

        migrationBuilder.DropColumn(
            name: "IsRelevant",
            table: "GmailMessages");

        migrationBuilder.DropColumn(
            name: "MessageCategory",
            table: "GmailMessages");
    }
}
