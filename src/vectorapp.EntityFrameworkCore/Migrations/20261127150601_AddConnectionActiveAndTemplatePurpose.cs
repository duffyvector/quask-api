using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddConnectionActiveAndTemplatePurpose : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TextMessagePurpose",
                table: "MessageTemplates",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Connections",
                type: "bit",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TextMessagePurpose",
                table: "MessageTemplates");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Connections");
        }
    }
}
