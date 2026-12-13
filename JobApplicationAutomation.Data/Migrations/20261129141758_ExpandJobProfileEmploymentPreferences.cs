using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationAutomation.Data.Migrations;

/// <inheritdoc />
public partial class _20261129141758_ExpandJobProfileEmploymentPreferences : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AdditionalEmploymentPreferences",
            table: "JobProfiles",
            type: "nvarchar(2000)",
            maxLength: 2000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "CompensationExpectations",
            table: "JobProfiles",
            type: "nvarchar(500)",
            maxLength: 500,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<bool>(
            name: "ConsiderHybridWithException",
            table: "JobProfiles",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "EmploymentTypes",
            table: "JobProfiles",
            type: "nvarchar(250)",
            maxLength: 250,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "GeographicRestrictions",
            table: "JobProfiles",
            type: "nvarchar(1000)",
            maxLength: 1000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "PreferredIndustries",
            table: "JobProfiles",
            type: "nvarchar(1000)",
            maxLength: 1000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "PreferredJobTitles",
            table: "JobProfiles",
            type: "nvarchar(1000)",
            maxLength: 1000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "WorkArrangementRequirement",
            table: "JobProfiles",
            type: "nvarchar(50)",
            maxLength: 50,
            nullable: false,
            defaultValue: "RemoteOnly");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AdditionalEmploymentPreferences",
            table: "JobProfiles");

        migrationBuilder.DropColumn(
            name: "CompensationExpectations",
            table: "JobProfiles");

        migrationBuilder.DropColumn(
            name: "ConsiderHybridWithException",
            table: "JobProfiles");

        migrationBuilder.DropColumn(
            name: "EmploymentTypes",
            table: "JobProfiles");

        migrationBuilder.DropColumn(
            name: "GeographicRestrictions",
            table: "JobProfiles");

        migrationBuilder.DropColumn(
            name: "PreferredIndustries",
            table: "JobProfiles");

        migrationBuilder.DropColumn(
            name: "PreferredJobTitles",
            table: "JobProfiles");

        migrationBuilder.DropColumn(
            name: "WorkArrangementRequirement",
            table: "JobProfiles");
    }
}
