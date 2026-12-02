using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class Addedfieldstohtmltemplate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Json",
                table: "HTMLTemplates",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TemplateRecordTypeId",
                table: "HTMLTemplates",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_HTMLTemplates_TemplateRecordTypeId",
                table: "HTMLTemplates",
                column: "TemplateRecordTypeId");

            migrationBuilder.AddForeignKey(
                name: "FK_HTMLTemplates_TemplateRecordTypes_TemplateRecordTypeId",
                table: "HTMLTemplates",
                column: "TemplateRecordTypeId",
                principalTable: "TemplateRecordTypes",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HTMLTemplates_TemplateRecordTypes_TemplateRecordTypeId",
                table: "HTMLTemplates");

            migrationBuilder.DropIndex(
                name: "IX_HTMLTemplates_TemplateRecordTypeId",
                table: "HTMLTemplates");

            migrationBuilder.DropColumn(
                name: "Json",
                table: "HTMLTemplates");

            migrationBuilder.DropColumn(
                name: "TemplateRecordTypeId",
                table: "HTMLTemplates");
        }
    }
}
