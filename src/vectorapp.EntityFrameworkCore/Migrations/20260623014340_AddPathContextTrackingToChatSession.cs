using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddPathContextTrackingToChatSession : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ActivePathId",
                table: "ChatSessions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ActivePathName",
                table: "ChatSessions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CollectedFieldsJson",
                table: "ChatSessions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CurrentFieldIndex",
                table: "ChatSessions",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActivePathId",
                table: "ChatSessions");

            migrationBuilder.DropColumn(
                name: "ActivePathName",
                table: "ChatSessions");

            migrationBuilder.DropColumn(
                name: "CollectedFieldsJson",
                table: "ChatSessions");

            migrationBuilder.DropColumn(
                name: "CurrentFieldIndex",
                table: "ChatSessions");
        }
    }
}
