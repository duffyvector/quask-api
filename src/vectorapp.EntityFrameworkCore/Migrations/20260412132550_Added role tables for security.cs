using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.Migrations
{
    /// <inheritdoc />
    public partial class Addedroletablesforsecurity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DashboardRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: true),
                    DashboardId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorUserId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DashboardRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DatasetRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: true),
                    DatasetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorUserId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatasetRoles", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DashboardRoles_DashboardId_RoleId",
                table: "DashboardRoles",
                columns: new[] { "DashboardId", "RoleId" });

            migrationBuilder.CreateIndex(
                name: "IX_DashboardRoles_TenantId_DashboardId",
                table: "DashboardRoles",
                columns: new[] { "TenantId", "DashboardId" });

            migrationBuilder.CreateIndex(
                name: "IX_DatasetRoles_DatasetId_RoleId",
                table: "DatasetRoles",
                columns: new[] { "DatasetId", "RoleId" });

            migrationBuilder.CreateIndex(
                name: "IX_DatasetRoles_TenantId_DatasetId",
                table: "DatasetRoles",
                columns: new[] { "TenantId", "DatasetId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DashboardRoles");

            migrationBuilder.DropTable(
                name: "DatasetRoles");
        }
    }
}
