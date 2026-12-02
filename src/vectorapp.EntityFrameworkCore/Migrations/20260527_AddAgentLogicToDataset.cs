using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.Migrations;

/// <inheritdoc />
public partial class AddAgentLogicToDataset : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AgentLogic",
            table: "Datasets",
            type: "nvarchar(max)",
            nullable: true,
            comment: "Declarative logic configuration for WebChat agents (JSON). Defines decision trees for routing and handling user queries.");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AgentLogic",
            table: "Datasets");
    }
}
