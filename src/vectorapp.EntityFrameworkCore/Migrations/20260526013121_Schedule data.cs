using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class Scheduledata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AppointmentNotes",
                table: "ChatSessions",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AppointmentStatus",
                table: "ChatSessions",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PreferredAppointmentDateTime",
                table: "ChatSessions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StoreId",
                table: "ChatSessions",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AppointmentNotes",
                table: "ChatSessions");

            migrationBuilder.DropColumn(
                name: "AppointmentStatus",
                table: "ChatSessions");

            migrationBuilder.DropColumn(
                name: "PreferredAppointmentDateTime",
                table: "ChatSessions");

            migrationBuilder.DropColumn(
                name: "StoreId",
                table: "ChatSessions");
        }
    }
}
