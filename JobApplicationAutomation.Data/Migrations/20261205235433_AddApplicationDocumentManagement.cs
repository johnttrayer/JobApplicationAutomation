using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobApplicationAutomation.Data.Migrations;

/// <inheritdoc />
public partial class _20261205235433_AddApplicationDocumentManagement : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ApplicationFolderPath",
            table: "JobApplications",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "");

        migrationBuilder.CreateTable(
            name: "JobApplicationDocuments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                JobApplicationId = table.Column<int>(type: "int", nullable: false),
                DocumentType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                RelativePath = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                ContentType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                Version = table.Column<int>(type: "int", nullable: false),
                IsCurrent = table.Column<bool>(type: "bit", nullable: false),
                Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_JobApplicationDocuments", x => x.Id);
                table.ForeignKey(
                    name: "FK_JobApplicationDocuments_JobApplications_JobApplicationId",
                    column: x => x.JobApplicationId,
                    principalTable: "JobApplications",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_JobApplicationDocuments_JobApplicationId",
            table: "JobApplicationDocuments",
            column: "JobApplicationId");

        migrationBuilder.CreateIndex(
            name: "IX_JobApplicationDocuments_JobApplicationId_DocumentType_FileName_Version",
            table: "JobApplicationDocuments",
            columns: new[] { "JobApplicationId", "DocumentType", "FileName", "Version" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "JobApplicationDocuments");

        migrationBuilder.DropColumn(
            name: "ApplicationFolderPath",
            table: "JobApplications");
    }
}
