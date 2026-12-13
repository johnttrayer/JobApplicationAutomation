using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationAutomation.Data.Migrations;

/// <inheritdoc />
public partial class _20261128205234_AddMonitoredGmailLabels : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "MonitoredGmailLabels",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                GmailLabelId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                IsSelected = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                DateAdded = table.Column<DateTime>(type: "datetime2", nullable: false),
                LastSynced = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MonitoredGmailLabels", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_MonitoredGmailLabels_GmailLabelId",
            table: "MonitoredGmailLabels",
            column: "GmailLabelId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "MonitoredGmailLabels");
    }
}
