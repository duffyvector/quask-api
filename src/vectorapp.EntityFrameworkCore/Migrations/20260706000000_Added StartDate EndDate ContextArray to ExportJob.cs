using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddedStartDateEndDateContextArraytoExportJob : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "StartDate",
                table: "ExportJobs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EndDate",
                table: "ExportJobs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContextArray",
                table: "ExportJobs",
                type: "nvarchar(10000)",
                maxLength: 10000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StartDate",
                table: "ExportJobs");

            migrationBuilder.DropColumn(
                name: "EndDate",
                table: "ExportJobs");

            migrationBuilder.DropColumn(
                name: "ContextArray",
                table: "ExportJobs");
        }
    }
}
