using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.Migrations
{
    /// <inheritdoc />
    public partial class AddedPromptHintstotheagent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PromptHints",
                table: "Datasets",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PromptHints",
                table: "Datasets");
        }
    }
}
