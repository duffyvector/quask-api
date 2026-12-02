using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddEntityFieldOverrides : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EntityFieldOverrides",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: true),
                    EntityName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FieldName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsSearchableOverride = table.Column<bool>(type: "bit", nullable: true),
                    IsFilterableOverride = table.Column<bool>(type: "bit", nullable: true),
                    IsSortableOverride = table.Column<bool>(type: "bit", nullable: true),
                    IsVisibleOverride = table.Column<bool>(type: "bit", nullable: true),
                    IsSensitiveOverride = table.Column<bool>(type: "bit", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorUserId = table.Column<long>(type: "bigint", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierUserId = table.Column<long>(type: "bigint", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeleterUserId = table.Column<long>(type: "bigint", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntityFieldOverrides", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EntityFieldOverrides_TenantId_EntityName",
                table: "EntityFieldOverrides",
                columns: new[] { "TenantId", "EntityName" });

            migrationBuilder.CreateIndex(
                name: "IX_EntityFieldOverrides_TenantId_EntityName_FieldName",
                table: "EntityFieldOverrides",
                columns: new[] { "TenantId", "EntityName", "FieldName" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EntityFieldOverrides");
        }
    }
}
