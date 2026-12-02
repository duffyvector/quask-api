using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class Convertedforinlineemailfieldstotemplate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmailBody",
                table: "Datasets");

            migrationBuilder.DropColumn(
                name: "EmailSubject",
                table: "Datasets");

            migrationBuilder.AddColumn<Guid>(
                name: "EmailTemplateId",
                table: "Datasets",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmailTemplateId",
                table: "Datasets");

            migrationBuilder.AddColumn<string>(
                name: "EmailBody",
                table: "Datasets",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailSubject",
                table: "Datasets",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }
    }
}
