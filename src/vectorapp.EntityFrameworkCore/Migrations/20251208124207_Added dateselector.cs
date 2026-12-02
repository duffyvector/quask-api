using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.Migrations
{
    /// <inheritdoc />
    public partial class Addeddateselector : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DateSelector",
                table: "Dashboards",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DateSelector",
                table: "Dashboards");
        }
    }
}
