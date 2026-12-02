using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddedDatasetIdtoexportjob : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ExportDatasetId",
                table: "ExportJobs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExportJobs_ExportDatasetId",
                table: "ExportJobs",
                column: "ExportDatasetId");

            migrationBuilder.AddForeignKey(
                name: "FK_ExportJobs_Datasets_ExportDatasetId",
                table: "ExportJobs",
                column: "ExportDatasetId",
                principalTable: "Datasets",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ExportJobs_Datasets_ExportDatasetId",
                table: "ExportJobs");

            migrationBuilder.DropIndex(
                name: "IX_ExportJobs_ExportDatasetId",
                table: "ExportJobs");

            migrationBuilder.DropColumn(
                name: "ExportDatasetId",
                table: "ExportJobs");
        }
    }
}
