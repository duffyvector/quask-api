using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class removedexportjobfromhtmltemplate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HTMLTemplates_ExportJobs_ExportJobId",
                table: "HTMLTemplates");

            migrationBuilder.DropIndex(
                name: "IX_HTMLTemplates_ExportJobId",
                table: "HTMLTemplates");

            migrationBuilder.DropColumn(
                name: "ExportJobId",
                table: "HTMLTemplates");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ExportJobId",
                table: "HTMLTemplates",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_HTMLTemplates_ExportJobId",
                table: "HTMLTemplates",
                column: "ExportJobId");

            migrationBuilder.AddForeignKey(
                name: "FK_HTMLTemplates_ExportJobs_ExportJobId",
                table: "HTMLTemplates",
                column: "ExportJobId",
                principalTable: "ExportJobs",
                principalColumn: "Id");
        }
    }
}
