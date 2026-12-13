using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationAutomation.Data.Migrations;

/// <inheritdoc />
public partial class _20261128220719_AddGmailMessages : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "GmailMessages",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                GmailMessageId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                ThreadId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Subject = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                From = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                To = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                Snippet = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                MessageDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                LabelIds = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                IsProcessed = table.Column<bool>(type: "bit", nullable: false),
                DateRetrieved = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GmailMessages", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_GmailMessages_GmailMessageId",
            table: "GmailMessages",
            column: "GmailMessageId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "GmailMessages");
    }
}
