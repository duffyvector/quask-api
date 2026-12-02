using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddedContactfields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Country",
                table: "Contacts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AccountingId",
                table: "Contacts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Commercial",
                table: "Contacts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "CompanyName",
                table: "Contacts",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DataSourceSystem",
                table: "Contacts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "DefaultOwnerId",
                table: "Contacts",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "DoNotCall",
                table: "Contacts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "DoNotEmail",
                table: "Contacts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "DoNotMail",
                table: "Contacts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "DoNotSellPersonalInfo",
                table: "Contacts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "DoNotSellToCustomer",
                table: "Contacts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "DoNotText",
                table: "Contacts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ExternalId",
                table: "Contacts",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FirstApptSetDtm",
                table: "Contacts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FirstContractDtm",
                table: "Contacts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FirstOpportunityDtm",
                table: "Contacts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Flagged",
                table: "Contacts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "FlaggedDetails",
                table: "Contacts",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FlaggedNotes",
                table: "Contacts",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HomeValue",
                table: "Contacts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HouseholdIncome",
                table: "Contacts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastContactDtm",
                table: "Contacts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SecondaryFirstName",
                table: "Contacts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SecondaryLastName",
                table: "Contacts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                table: "Contacts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UtmCampaign",
                table: "Contacts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UtmMedium",
                table: "Contacts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UtmSource",
                table: "Contacts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WebId",
                table: "Contacts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "YearHomeBuilt",
                table: "Contacts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "YearHomePurchased",
                table: "Contacts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerType",
                table: "Contacts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                computedColumnSql: "CASE WHEN [FirstContractDtm] IS NOT NULL THEN N'Customer' WHEN [FirstApptSetDtm] IS NOT NULL THEN N'Qualified Lead' ELSE N'Lead' END",
                stored: true);

            migrationBuilder.AddColumn<string>(
                name: "FullName",
                table: "Contacts",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true,
                computedColumnSql: "CASE WHEN [Commercial] = 1 THEN COALESCE(NULLIF(LTRIM(RTRIM([CompanyName])), N''), NULLIF(LTRIM(RTRIM(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM([FirstName])), N''), NULLIF(LTRIM(RTRIM([LastName])), N''), NULLIF(LTRIM(RTRIM([SecondaryFirstName])), N''), NULLIF(LTRIM(RTRIM([SecondaryLastName])), N'')))), N''), N'') ELSE COALESCE(NULLIF(LTRIM(RTRIM(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM([FirstName])), N''), NULLIF(LTRIM(RTRIM([LastName])), N''), NULLIF(LTRIM(RTRIM([SecondaryFirstName])), N''), NULLIF(LTRIM(RTRIM([SecondaryLastName])), N'')))), N''), NULLIF(LTRIM(RTRIM([CompanyName])), N''), N'') END",
                stored: true);

            migrationBuilder.AddColumn<string>(
                name: "SortName",
                table: "Contacts",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true,
                computedColumnSql: "CASE WHEN [Commercial] = 1 THEN COALESCE(NULLIF(LTRIM(RTRIM([CompanyName])), N''), NULLIF(LTRIM(RTRIM(CONCAT(COALESCE(NULLIF(LTRIM(RTRIM([LastName])), N''), N''), CASE WHEN NULLIF(LTRIM(RTRIM([LastName])), N'') IS NOT NULL AND NULLIF(LTRIM(RTRIM([FirstName])), N'') IS NOT NULL THEN N', ' ELSE N'' END, COALESCE(NULLIF(LTRIM(RTRIM([FirstName])), N''), N'')))), N''), N'') ELSE COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(COALESCE(NULLIF(LTRIM(RTRIM([LastName])), N''), N''), CASE WHEN NULLIF(LTRIM(RTRIM([LastName])), N'') IS NOT NULL AND NULLIF(LTRIM(RTRIM([FirstName])), N'') IS NOT NULL THEN N', ' ELSE N'' END, COALESCE(NULLIF(LTRIM(RTRIM([FirstName])), N''), N'')))), N''), NULLIF(LTRIM(RTRIM([CompanyName])), N''), N'') END",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "IX_Contacts_DefaultOwnerId",
                table: "Contacts",
                column: "DefaultOwnerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Contacts_AbpUsers_DefaultOwnerId",
                table: "Contacts",
                column: "DefaultOwnerId",
                principalTable: "AbpUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Contacts_AbpUsers_DefaultOwnerId",
                table: "Contacts");

            migrationBuilder.DropIndex(
                name: "IX_Contacts_DefaultOwnerId",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "CustomerType",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "FullName",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "SortName",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "AccountingId",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "Commercial",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "CompanyName",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "DataSourceSystem",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "DefaultOwnerId",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "DoNotCall",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "DoNotEmail",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "DoNotMail",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "DoNotSellPersonalInfo",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "DoNotSellToCustomer",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "DoNotText",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "ExternalId",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "FirstApptSetDtm",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "FirstContractDtm",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "FirstOpportunityDtm",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "Flagged",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "FlaggedDetails",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "FlaggedNotes",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "HomeValue",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "HouseholdIncome",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "LastContactDtm",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "SecondaryFirstName",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "SecondaryLastName",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "UtmCampaign",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "UtmMedium",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "UtmSource",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "WebId",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "YearHomeBuilt",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "YearHomePurchased",
                table: "Contacts");

            migrationBuilder.AlterColumn<string>(
                name: "Country",
                table: "Contacts",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);
        }
    }
}
