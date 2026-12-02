using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class MakeOpportunityStatusComputedAndAddGeoFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Latitude",
                table: "Contacts",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Longitude",
                table: "Contacts",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Latitude",
                table: "Appointments",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Longitude",
                table: "Appointments",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Opportunities",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true,
                computedColumnSql: "CASE WHEN [FirstContractDtm] IS NOT NULL THEN N'Sold' WHEN [CanceledDtm] IS NOT NULL THEN N'Reschedule' WHEN [Lost] = 1 THEN N'Lost' WHEN [Rehash] = 1 THEN N'Rehash' WHEN [FirstQuoteDtm] IS NOT NULL THEN N'Demoed, Not Sold' WHEN [FirstAppointmentDtm] IS NOT NULL THEN N'Scheduled' ELSE N'New' END",
                stored: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(40)",
                oldMaxLength: 40,
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "Appointments");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Opportunities",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(40)",
                oldMaxLength: 40,
                oldNullable: true,
                oldComputedColumnSql: "CASE WHEN [FirstContractDtm] IS NOT NULL THEN N'Sold' WHEN [CanceledDtm] IS NOT NULL THEN N'Reschedule' WHEN [Lost] = 1 THEN N'Lost' WHEN [Rehash] = 1 THEN N'Rehash' WHEN [FirstQuoteDtm] IS NOT NULL THEN N'Demoed, Not Sold' WHEN [FirstAppointmentDtm] IS NOT NULL THEN N'Scheduled' ELSE N'New' END");
        }
    }
}
