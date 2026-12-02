using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.Migrations;

/// <inheritdoc />
public partial class AddWebCrawlJobTracking : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "WebCrawlJobs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TenantId = table.Column<int>(type: "int", nullable: true),
                DatasetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BaseUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                StartTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                CompletionTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                DurationMilliseconds = table.Column<long>(type: "bigint", nullable: true),
                PagesAttempted = table.Column<int>(type: "int", nullable: false),
                PagesSucceeded = table.Column<int>(type: "int", nullable: false),
                PagesFailed = table.Column<int>(type: "int", nullable: false),
                ChunksCreated = table.Column<int>(type: "int", nullable: false),
                ChunksUpdated = table.Column<int>(type: "int", nullable: false),
                ClearedExistingChunks = table.Column<bool>(type: "bit", nullable: false),
                CalculatedEmbeddings = table.Column<bool>(type: "bit", nullable: false),
                ErrorMessage = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                Summary = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                UserId = table.Column<long>(type: "bigint", nullable: true),
                CreatorUserId = table.Column<long>(type: "bigint", nullable: true),
                CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WebCrawlJobs", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "WebCrawlPageAudits",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TenantId = table.Column<int>(type: "int", nullable: true),
                WebCrawlJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                PageUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                HttpStatusCode = table.Column<int>(type: "int", nullable: true),
                IsSuccessful = table.Column<bool>(type: "bit", nullable: false),
                ChunksCreated = table.Column<int>(type: "int", nullable: false),
                ChunksUpdated = table.Column<int>(type: "int", nullable: false),
                ErrorMessage = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                DurationMilliseconds = table.Column<long>(type: "bigint", nullable: true),
                PageTitle = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                ContentLength = table.Column<int>(type: "int", nullable: false),
                CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WebCrawlPageAudits", x => x.Id);
                table.ForeignKey(
                    name: "FK_WebCrawlPageAudits_WebCrawlJobs_WebCrawlJobId",
                    column: x => x.WebCrawlJobId,
                    principalTable: "WebCrawlJobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_WebCrawlJobs_CreationTime",
            table: "WebCrawlJobs",
            column: "CreationTime");

        migrationBuilder.CreateIndex(
            name: "IX_WebCrawlJobs_Status",
            table: "WebCrawlJobs",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_WebCrawlJobs_TenantId_DatasetId",
            table: "WebCrawlJobs",
            columns: new[] { "TenantId", "DatasetId" });

        migrationBuilder.CreateIndex(
            name: "IX_WebCrawlPageAudits_IsSuccessful",
            table: "WebCrawlPageAudits",
            column: "IsSuccessful");

        migrationBuilder.CreateIndex(
            name: "IX_WebCrawlPageAudits_TenantId_WebCrawlJobId",
            table: "WebCrawlPageAudits",
            columns: new[] { "TenantId", "WebCrawlJobId" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "WebCrawlPageAudits");

        migrationBuilder.DropTable(
            name: "WebCrawlJobs");
    }
}
