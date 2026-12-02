using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.Migrations;

/// <inheritdoc />
public partial class AddTextContentHashToKnowledgeChunk : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "TextContentHash",
            table: "KnowledgeChunks",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateIndex(
            name: "IX_KnowledgeChunks_TextContentHash",
            table: "KnowledgeChunks",
            column: "TextContentHash");

        // Populate TextContentHash for existing records by computing hash of ChunkText
        migrationBuilder.Sql(
            @"UPDATE KnowledgeChunks 
              SET TextContentHash = CAST(HASHBYTES('SHA2_256', ISNULL(ChunkText, '')) AS INT)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_KnowledgeChunks_TextContentHash",
            table: "KnowledgeChunks");

        migrationBuilder.DropColumn(
            name: "TextContentHash",
            table: "KnowledgeChunks");
    }
}
