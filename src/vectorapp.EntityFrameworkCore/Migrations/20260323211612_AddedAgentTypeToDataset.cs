using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.Migrations
{
    /// <inheritdoc />
    public partial class AddedAgentTypeToDataset : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AgentConfiguration",
                table: "Datasets",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AgentType",
                table: "Datasets",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OutputTemplate",
                table: "Datasets",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AgentConfiguration",
                table: "Datasets");

            migrationBuilder.DropColumn(
                name: "AgentType",
                table: "Datasets");

            migrationBuilder.DropColumn(
                name: "OutputTemplate",
                table: "Datasets");
        }
    }
}
