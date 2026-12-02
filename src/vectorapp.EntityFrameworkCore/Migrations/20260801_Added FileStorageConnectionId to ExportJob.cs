using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddedFileStorageConnectionIdToExportJob : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            /*
            migrationBuilder.AddColumn<Guid>(
                name: "FileStorageConnectionId",
                table: "ExportJobs",
                type: "uniqueidentifier",
                nullable: true);
            migrationBuilder.CreateIndex(
                name: "IX_ExportJobs_FileStorageConnectionId",
                table: "ExportJobs",
                column: "FileStorageConnectionId");

            migrationBuilder.AddForeignKey(
                name: "FK_ExportJobs_AppConnections_FileStorageConnectionId",
                table: "ExportJobs",
                column: "FileStorageConnectionId",
                principalTable: "AppConnections",
                principalColumn: "Id");
            */
        }


        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ExportJobs_AppConnections_FileStorageConnectionId",
                table: "ExportJobs");

            migrationBuilder.DropIndex(
                name: "IX_ExportJobs_FileStorageConnectionId",
                table: "ExportJobs");

            migrationBuilder.DropColumn(
                name: "FileStorageConnectionId",
                table: "ExportJobs");
        }
    }
}
