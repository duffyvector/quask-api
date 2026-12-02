using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddedfieldsforOpps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Opportunities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Comments = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    TakenOnDtm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    LastContactDtm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FirstAppointmentDtm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FirstQuoteDtm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FirstContractDtm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CanceledDtm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FollowUpDtm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Rehash = table.Column<bool>(type: "bit", nullable: false),
                    Lost = table.Column<bool>(type: "bit", nullable: false),
                    Channel = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Interest1 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Interest2 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Interest3 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Interest4 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Interest5 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Quantity1 = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Quantity2 = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Quantity3 = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Quantity4 = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Quantity5 = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    UtmCampaign = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    UtmSource = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    UtmMedium = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ExternalId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LostReason = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ProductCategory1Id = table.Column<long>(type: "bigint", nullable: true),
                    ProductCategory2Id = table.Column<long>(type: "bigint", nullable: true),
                    ProductCategory3Id = table.Column<long>(type: "bigint", nullable: true),
                    ProductCategory4Id = table.Column<long>(type: "bigint", nullable: true),
                    ProductCategory5Id = table.Column<long>(type: "bigint", nullable: true),
                    TakerId = table.Column<long>(type: "bigint", nullable: true),
                    OpportunitySourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OwnerId = table.Column<long>(type: "bigint", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorUserId = table.Column<long>(type: "bigint", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierUserId = table.Column<long>(type: "bigint", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeleterUserId = table.Column<long>(type: "bigint", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Opportunities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Opportunities_AbpUsers_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "AbpUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Opportunities_AbpUsers_TakerId",
                        column: x => x.TakerId,
                        principalTable: "AbpUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Opportunities_OpportunitySources_OpportunitySourceId",
                        column: x => x.OpportunitySourceId,
                        principalTable: "OpportunitySources",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Opportunities_ProductCategories_ProductCategory1Id",
                        column: x => x.ProductCategory1Id,
                        principalTable: "ProductCategories",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Opportunities_ProductCategories_ProductCategory2Id",
                        column: x => x.ProductCategory2Id,
                        principalTable: "ProductCategories",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Opportunities_ProductCategories_ProductCategory3Id",
                        column: x => x.ProductCategory3Id,
                        principalTable: "ProductCategories",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Opportunities_ProductCategories_ProductCategory4Id",
                        column: x => x.ProductCategory4Id,
                        principalTable: "ProductCategories",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Opportunities_ProductCategories_ProductCategory5Id",
                        column: x => x.ProductCategory5Id,
                        principalTable: "ProductCategories",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_OpportunitySourceId",
                table: "Opportunities",
                column: "OpportunitySourceId");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_OwnerId",
                table: "Opportunities",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_ProductCategory1Id",
                table: "Opportunities",
                column: "ProductCategory1Id");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_ProductCategory2Id",
                table: "Opportunities",
                column: "ProductCategory2Id");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_ProductCategory3Id",
                table: "Opportunities",
                column: "ProductCategory3Id");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_ProductCategory4Id",
                table: "Opportunities",
                column: "ProductCategory4Id");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_ProductCategory5Id",
                table: "Opportunities",
                column: "ProductCategory5Id");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_TakerId",
                table: "Opportunities",
                column: "TakerId");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_TenantId",
                table: "Opportunities",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Opportunities");
        }
    }
}
