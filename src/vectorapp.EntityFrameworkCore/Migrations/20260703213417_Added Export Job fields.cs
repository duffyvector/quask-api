using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddedExportJobfields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DataConnection",
                table: "ExportJobs");

            migrationBuilder.DropColumn(
                name: "ExportConnection",
                table: "ExportJobs");

            migrationBuilder.AddColumn<Guid>(
                name: "ExportConnectionId",
                table: "ExportJobs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ImportConnectionId",
                table: "ExportJobs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExportJobs_ExportConnectionId",
                table: "ExportJobs",
                column: "ExportConnectionId");

            migrationBuilder.CreateIndex(
                name: "IX_ExportJobs_ImportConnectionId",
                table: "ExportJobs",
                column: "ImportConnectionId");

            migrationBuilder.AddForeignKey(
                name: "FK_ExportJobs_Connections_ExportConnectionId",
                table: "ExportJobs",
                column: "ExportConnectionId",
                principalTable: "Connections",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ExportJobs_Connections_ImportConnectionId",
                table: "ExportJobs",
                column: "ImportConnectionId",
                principalTable: "Connections",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ExportJobs_Connections_ExportConnectionId",
                table: "ExportJobs");

            migrationBuilder.DropForeignKey(
                name: "FK_ExportJobs_Connections_ImportConnectionId",
                table: "ExportJobs");

            migrationBuilder.DropIndex(
                name: "IX_ExportJobs_ExportConnectionId",
                table: "ExportJobs");

            migrationBuilder.DropIndex(
                name: "IX_ExportJobs_ImportConnectionId",
                table: "ExportJobs");

            migrationBuilder.DropColumn(
                name: "ExportConnectionId",
                table: "ExportJobs");

            migrationBuilder.DropColumn(
                name: "ImportConnectionId",
                table: "ExportJobs");

            migrationBuilder.AddColumn<int>(
                name: "DataConnection",
                table: "ExportJobs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ExportConnection",
                table: "ExportJobs",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}
