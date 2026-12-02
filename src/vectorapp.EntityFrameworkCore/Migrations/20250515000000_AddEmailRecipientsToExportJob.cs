using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.Migrations;

/// <inheritdoc />
public partial class AddEmailRecipientsToExportJob : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        /*
        migrationBuilder.AddColumn<string>(
            name: "EmailRecipients",
            table: "ExportJobs",
            type: "nvarchar(1000)",
            maxLength: 1000,
            nullable: true);
        */
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "EmailRecipients",
            table: "ExportJobs");
    }
}
