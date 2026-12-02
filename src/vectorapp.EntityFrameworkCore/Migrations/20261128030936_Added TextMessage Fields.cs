using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddedTextMessageFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ContactId",
                table: "TextMessages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "DeleterUserId",
                table: "TextMessages",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletionTime",
                table: "TextMessages",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "TextMessages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastModificationTime",
                table: "TextMessages",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "LastModifierUserId",
                table: "TextMessages",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Media1",
                table: "TextMessages",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Media10",
                table: "TextMessages",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Media2",
                table: "TextMessages",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Media3",
                table: "TextMessages",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Media4",
                table: "TextMessages",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Media5",
                table: "TextMessages",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Media6",
                table: "TextMessages",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Media7",
                table: "TextMessages",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Media8",
                table: "TextMessages",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Media9",
                table: "TextMessages",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);
            /*

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "MessageTemplates",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);
            */

            migrationBuilder.CreateIndex(
                name: "IX_TextMessages_ContactId",
                table: "TextMessages",
                column: "ContactId");

            migrationBuilder.AddForeignKey(
                name: "FK_TextMessages_Contacts_ContactId",
                table: "TextMessages",
                column: "ContactId",
                principalTable: "Contacts",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TextMessages_Contacts_ContactId",
                table: "TextMessages");

            migrationBuilder.DropIndex(
                name: "IX_TextMessages_ContactId",
                table: "TextMessages");

            migrationBuilder.DropColumn(
                name: "ContactId",
                table: "TextMessages");

            migrationBuilder.DropColumn(
                name: "DeleterUserId",
                table: "TextMessages");

            migrationBuilder.DropColumn(
                name: "DeletionTime",
                table: "TextMessages");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "TextMessages");

            migrationBuilder.DropColumn(
                name: "LastModificationTime",
                table: "TextMessages");

            migrationBuilder.DropColumn(
                name: "LastModifierUserId",
                table: "TextMessages");

            migrationBuilder.DropColumn(
                name: "Media1",
                table: "TextMessages");

            migrationBuilder.DropColumn(
                name: "Media10",
                table: "TextMessages");

            migrationBuilder.DropColumn(
                name: "Media2",
                table: "TextMessages");

            migrationBuilder.DropColumn(
                name: "Media3",
                table: "TextMessages");

            migrationBuilder.DropColumn(
                name: "Media4",
                table: "TextMessages");

            migrationBuilder.DropColumn(
                name: "Media5",
                table: "TextMessages");

            migrationBuilder.DropColumn(
                name: "Media6",
                table: "TextMessages");

            migrationBuilder.DropColumn(
                name: "Media7",
                table: "TextMessages");

            migrationBuilder.DropColumn(
                name: "Media8",
                table: "TextMessages");

            migrationBuilder.DropColumn(
                name: "Media9",
                table: "TextMessages");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "MessageTemplates");
        }
    }
}
