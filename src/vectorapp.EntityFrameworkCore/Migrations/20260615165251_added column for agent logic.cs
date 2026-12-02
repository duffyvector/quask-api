using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class addedcolumnforagentlogic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Counties_PostalCodes_PostalCodeId",
                table: "Counties");

            migrationBuilder.DropTable(
                name: "PostalCodes");

            migrationBuilder.DropIndex(
                name: "IX_Counties_PostalCodeId",
                table: "Counties");

            migrationBuilder.DropIndex(
                name: "IX_Counties_TenantId_PostalCodeId",
                table: "Counties");

            migrationBuilder.DropColumn(
                name: "PostalCodeId",
                table: "Counties");

            migrationBuilder.AddColumn<int>(
                name: "TextContentHash",
                table: "KnowledgeChunks",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "AgentLogic",
                table: "Datasets",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PostalCode",
                table: "Counties",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "State",
                table: "Counties",
                type: "nvarchar(2)",
                maxLength: 2,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "WebCrawlJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: true),
                    DatasetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BaseUrl = table.Column<string>(type: "nvarchar(max)", nullable: false),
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
                name: "IX_Counties_PostalCode",
                table: "Counties",
                column: "PostalCode");

            migrationBuilder.CreateIndex(
                name: "IX_Counties_PostalCode_State",
                table: "Counties",
                columns: new[] { "PostalCode", "State" });

            migrationBuilder.CreateIndex(
                name: "IX_Counties_TenantId",
                table: "Counties",
                column: "TenantId");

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

            migrationBuilder.CreateIndex(
                name: "IX_WebCrawlPageAudits_WebCrawlJobId",
                table: "WebCrawlPageAudits",
                column: "WebCrawlJobId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WebCrawlPageAudits");

            migrationBuilder.DropTable(
                name: "WebCrawlJobs");

            migrationBuilder.DropIndex(
                name: "IX_Counties_PostalCode",
                table: "Counties");

            migrationBuilder.DropIndex(
                name: "IX_Counties_PostalCode_State",
                table: "Counties");

            migrationBuilder.DropIndex(
                name: "IX_Counties_TenantId",
                table: "Counties");

            migrationBuilder.DropColumn(
                name: "TextContentHash",
                table: "KnowledgeChunks");

            migrationBuilder.DropColumn(
                name: "AgentLogic",
                table: "Datasets");

            migrationBuilder.DropColumn(
                name: "PostalCode",
                table: "Counties");

            migrationBuilder.DropColumn(
                name: "State",
                table: "Counties");

            migrationBuilder.AddColumn<int>(
                name: "PostalCodeId",
                table: "Counties",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "PostalCodes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorUserId = table.Column<long>(type: "bigint", nullable: true),
                    DeleterUserId = table.Column<long>(type: "bigint", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierUserId = table.Column<long>(type: "bigint", nullable: true),
                    TenantId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PostalCodes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Counties_PostalCodeId",
                table: "Counties",
                column: "PostalCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_Counties_TenantId_PostalCodeId",
                table: "Counties",
                columns: new[] { "TenantId", "PostalCodeId" });

            migrationBuilder.CreateIndex(
                name: "IX_PostalCodes_Code",
                table: "PostalCodes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PostalCodes_TenantId",
                table: "PostalCodes",
                column: "TenantId");

            migrationBuilder.AddForeignKey(
                name: "FK_Counties_PostalCodes_PostalCodeId",
                table: "Counties",
                column: "PostalCodeId",
                principalTable: "PostalCodes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
