using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantCompanyProfileFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "AbpTenants",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "AbpTenants",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "County",
                table: "AbpTenants",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DocumentFooter",
                table: "AbpTenants",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DocumentHeader",
                table: "AbpTenants",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "AbpTenants",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailSignature",
                table: "AbpTenants",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                table: "AbpTenants",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LicenseInformation",
                table: "AbpTenants",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                table: "AbpTenants",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                table: "AbpTenants",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PostalCode",
                table: "AbpTenants",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SocialLinksJson",
                table: "AbpTenants",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "State",
                table: "AbpTenants",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TextSignature",
                table: "AbpTenants",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Website",
                table: "AbpTenants",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Address",
                table: "AbpTenants");

            migrationBuilder.DropColumn(
                name: "City",
                table: "AbpTenants");

            migrationBuilder.DropColumn(
                name: "County",
                table: "AbpTenants");

            migrationBuilder.DropColumn(
                name: "DocumentFooter",
                table: "AbpTenants");

            migrationBuilder.DropColumn(
                name: "DocumentHeader",
                table: "AbpTenants");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "AbpTenants");

            migrationBuilder.DropColumn(
                name: "EmailSignature",
                table: "AbpTenants");

            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "AbpTenants");

            migrationBuilder.DropColumn(
                name: "LicenseInformation",
                table: "AbpTenants");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "AbpTenants");

            migrationBuilder.DropColumn(
                name: "Phone",
                table: "AbpTenants");

            migrationBuilder.DropColumn(
                name: "PostalCode",
                table: "AbpTenants");

            migrationBuilder.DropColumn(
                name: "SocialLinksJson",
                table: "AbpTenants");

            migrationBuilder.DropColumn(
                name: "State",
                table: "AbpTenants");

            migrationBuilder.DropColumn(
                name: "TextSignature",
                table: "AbpTenants");

            migrationBuilder.DropColumn(
                name: "Website",
                table: "AbpTenants");
        }
    }
}
