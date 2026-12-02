using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddToNumberAndContactInfoToTextMessageOutbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ContactInformationId",
                table: "TextMessageOutbox",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ToNumber",
                table: "TextMessageOutbox",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TextMessageOutbox_ContactInformationId",
                table: "TextMessageOutbox",
                column: "ContactInformationId");

            migrationBuilder.AddForeignKey(
                name: "FK_TextMessageOutbox_ContactInformations_ContactInformationId",
                table: "TextMessageOutbox",
                column: "ContactInformationId",
                principalTable: "ContactInformations",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TextMessageOutbox_ContactInformations_ContactInformationId",
                table: "TextMessageOutbox");

            migrationBuilder.DropIndex(
                name: "IX_TextMessageOutbox_ContactInformationId",
                table: "TextMessageOutbox");

            migrationBuilder.DropColumn(
                name: "ContactInformationId",
                table: "TextMessageOutbox");

            migrationBuilder.DropColumn(
                name: "ToNumber",
                table: "TextMessageOutbox");
        }
    }
}
