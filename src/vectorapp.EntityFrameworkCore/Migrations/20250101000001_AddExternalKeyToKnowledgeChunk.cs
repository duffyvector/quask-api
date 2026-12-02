using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.Migrations
{
    /// <inheritdoc />
    public partial class AddExternalKeyToKnowledgeChunk : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExternalKey",
                table: "KnowledgeChunks",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeChunks_DatasetId_ExternalKey",
                table: "KnowledgeChunks",
                columns: new[] { "DatasetId", "ExternalKey" },
                unique: false,
                filter: "[ExternalKey] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_KnowledgeChunks_DatasetId_ExternalKey",
                table: "KnowledgeChunks");

            migrationBuilder.DropColumn(
                name: "ExternalKey",
                table: "KnowledgeChunks");
        }
    }
}
