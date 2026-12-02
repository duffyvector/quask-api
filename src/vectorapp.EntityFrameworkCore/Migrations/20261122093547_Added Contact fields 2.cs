using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddedContactfields2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "SortName",
                table: "Contacts",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true,
                computedColumnSql: "CASE WHEN [Commercial] = 1 THEN COALESCE(NULLIF(LTRIM(RTRIM([CompanyName])), N''), NULLIF(LTRIM(RTRIM(CONCAT(COALESCE(NULLIF(LTRIM(RTRIM([LastName])), N''), N''), CASE WHEN NULLIF(LTRIM(RTRIM([LastName])), N'') IS NOT NULL AND NULLIF(LTRIM(RTRIM([FirstName])), N'') IS NOT NULL THEN N', ' ELSE N'' END, COALESCE(NULLIF(LTRIM(RTRIM([FirstName])), N''), N'')))), N''), N'') ELSE COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(COALESCE(NULLIF(LTRIM(RTRIM([LastName])), N''), N''), CASE WHEN NULLIF(LTRIM(RTRIM([LastName])), N'') IS NOT NULL AND NULLIF(LTRIM(RTRIM([FirstName])), N'') IS NOT NULL THEN N', ' ELSE N'' END, COALESCE(NULLIF(LTRIM(RTRIM([FirstName])), N''), N'')))), N''), NULLIF(LTRIM(RTRIM([CompanyName])), N''), N'') END",
                stored: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(400)",
                oldMaxLength: 400,
                oldNullable: true,
                oldComputedColumnSql: "CASE WHEN [Commercial] = 1 THEN COALESCE(NULLIF(LTRIM(RTRIM([CompanyName])), N''), NULLIF(LTRIM(RTRIM(CONCAT(COALESCE(NULLIF(LTRIM(RTRIM([LastName])), N''), N''), CASE WHEN NULLIF(LTRIM(RTRIM([LastName])), N'') IS NOT NULL AND NULLIF(LTRIM(RTRIM([FirstName])), N'') IS NOT NULL THEN N', ' ELSE N'' END, COALESCE(NULLIF(LTRIM(RTRIM([FirstName])), N''), N'')))), N''), N'') ELSE COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(COALESCE(NULLIF(LTRIM(RTRIM([LastName])), N''), N''), CASE WHEN NULLIF(LTRIM(RTRIM([LastName])), N'') IS NOT NULL AND NULLIF(LTRIM(RTRIM([FirstName])), N'') IS NOT NULL THEN N', ' ELSE N'' END, COALESCE(NULLIF(LTRIM(RTRIM([FirstName])), N''), N'')))), N''), NULLIF(LTRIM(RTRIM([CompanyName])), N''), N'') END",
                oldStored: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "SortName",
                table: "Contacts",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true,
                computedColumnSql: "CASE WHEN [Commercial] = 1 THEN COALESCE(NULLIF(LTRIM(RTRIM([CompanyName])), N''), NULLIF(LTRIM(RTRIM(CONCAT(COALESCE(NULLIF(LTRIM(RTRIM([LastName])), N''), N''), CASE WHEN NULLIF(LTRIM(RTRIM([LastName])), N'') IS NOT NULL AND NULLIF(LTRIM(RTRIM([FirstName])), N'') IS NOT NULL THEN N', ' ELSE N'' END, COALESCE(NULLIF(LTRIM(RTRIM([FirstName])), N''), N'')))), N''), N'') ELSE COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(COALESCE(NULLIF(LTRIM(RTRIM([LastName])), N''), N''), CASE WHEN NULLIF(LTRIM(RTRIM([LastName])), N'') IS NOT NULL AND NULLIF(LTRIM(RTRIM([FirstName])), N'') IS NOT NULL THEN N', ' ELSE N'' END, COALESCE(NULLIF(LTRIM(RTRIM([FirstName])), N''), N'')))), N''), NULLIF(LTRIM(RTRIM([CompanyName])), N''), N'') END",
                stored: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(400)",
                oldMaxLength: 400,
                oldNullable: true,
                oldComputedColumnSql: "CASE WHEN [Commercial] = 1 THEN COALESCE(NULLIF(LTRIM(RTRIM([CompanyName])), N''), NULLIF(LTRIM(RTRIM(CONCAT(COALESCE(NULLIF(LTRIM(RTRIM([LastName])), N''), N''), CASE WHEN NULLIF(LTRIM(RTRIM([LastName])), N'') IS NOT NULL AND NULLIF(LTRIM(RTRIM([FirstName])), N'') IS NOT NULL THEN N', ' ELSE N'' END, COALESCE(NULLIF(LTRIM(RTRIM([FirstName])), N''), N'')))), N''), N'') ELSE COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(COALESCE(NULLIF(LTRIM(RTRIM([LastName])), N''), N''), CASE WHEN NULLIF(LTRIM(RTRIM([LastName])), N'') IS NOT NULL AND NULLIF(LTRIM(RTRIM([FirstName])), N'') IS NOT NULL THEN N', ' ELSE N'' END, COALESCE(NULLIF(LTRIM(RTRIM([FirstName])), N''), N'')))), N''), NULLIF(LTRIM(RTRIM([CompanyName])), N''), N'') END",
                oldStored: true);
        }
    }
}
