using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class MakeContactInformationNormalizedValueComputed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "NormalizedValue",
                table: "ContactInformations",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                computedColumnSql: "CASE WHEN [Value] IS NULL OR LTRIM(RTRIM([Value])) = N'' THEN NULL WHEN LEN(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM([Value])), N' ', N''), N'(', N''), N')', N''), N'-', N''), N'.', N''), N'+', N''), N'/', N''), N'\\', N'')) = 10 THEN N'+1' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM([Value])), N' ', N''), N'(', N''), N')', N''), N'-', N''), N'.', N''), N'+', N''), N'/', N''), N'\\', N'') WHEN LEN(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM([Value])), N' ', N''), N'(', N''), N')', N''), N'-', N''), N'.', N''), N'+', N''), N'/', N''), N'\\', N'')) = 11 AND LEFT(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM([Value])), N' ', N''), N'(', N''), N')', N''), N'-', N''), N'.', N''), N'+', N''), N'/', N''), N'\\', N''), 1) = N'1' THEN N'+' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM([Value])), N' ', N''), N'(', N''), N')', N''), N'-', N''), N'.', N''), N'+', N''), N'/', N''), N'\\', N'') ELSE NULL END",
                stored: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ContactInformations_TenantId_NormalizedValue",
                table: "ContactInformations",
                columns: new[] { "TenantId", "NormalizedValue" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ContactInformations_TenantId_NormalizedValue",
                table: "ContactInformations");

            migrationBuilder.AlterColumn<string>(
                name: "NormalizedValue",
                table: "ContactInformations",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true,
                oldComputedColumnSql: "CASE WHEN [Value] IS NULL OR LTRIM(RTRIM([Value])) = N'' THEN NULL WHEN LEN(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM([Value])), N' ', N''), N'(', N''), N')', N''), N'-', N''), N'.', N''), N'+', N''), N'/', N''), N'\\', N'')) = 10 THEN N'+1' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM([Value])), N' ', N''), N'(', N''), N')', N''), N'-', N''), N'.', N''), N'+', N''), N'/', N''), N'\\', N'') WHEN LEN(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM([Value])), N' ', N''), N'(', N''), N')', N''), N'-', N''), N'.', N''), N'+', N''), N'/', N''), N'\\', N'')) = 11 AND LEFT(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM([Value])), N' ', N''), N'(', N''), N')', N''), N'-', N''), N'.', N''), N'+', N''), N'/', N''), N'\\', N''), 1) = N'1' THEN N'+' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM([Value])), N' ', N''), N'(', N''), N')', N''), N'-', N''), N'.', N''), N'+', N''), N'/', N''), N'\\', N'') ELSE NULL END");
        }
    }
}
