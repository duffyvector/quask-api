using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddMessageTemplateRecordTypeId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TemplateRecordTypeId",
                table: "MessageTemplates",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql(@"
UPDATE mt
SET mt.TemplateRecordTypeId = matched.Id
FROM MessageTemplates mt
CROSS APPLY (
    SELECT TOP 1 trt.Id
    FROM TemplateRecordTypes trt
    WHERE trt.Name = mt.Category
      AND ((trt.TenantId = mt.TenantId) OR (trt.TenantId IS NULL AND mt.TenantId IS NULL))
    ORDER BY trt.CreationTime, trt.Id
) matched
WHERE mt.TemplateRecordTypeId IS NULL
  AND mt.Category IS NOT NULL
  AND LTRIM(RTRIM(mt.Category)) <> N'';
");

            migrationBuilder.CreateIndex(
                name: "IX_MessageTemplates_TemplateRecordTypeId",
                table: "MessageTemplates",
                column: "TemplateRecordTypeId");

            migrationBuilder.AddForeignKey(
                name: "FK_MessageTemplates_TemplateRecordTypes_TemplateRecordTypeId",
                table: "MessageTemplates",
                column: "TemplateRecordTypeId",
                principalTable: "TemplateRecordTypes",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MessageTemplates_TemplateRecordTypes_TemplateRecordTypeId",
                table: "MessageTemplates");

            migrationBuilder.DropIndex(
                name: "IX_MessageTemplates_TemplateRecordTypeId",
                table: "MessageTemplates");

            migrationBuilder.DropColumn(
                name: "TemplateRecordTypeId",
                table: "MessageTemplates");
        }
    }
}
