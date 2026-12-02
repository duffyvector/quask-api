using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddedAppointments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Appointments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: true),
                    Comments = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Type = table.Column<int>(type: "int", nullable: false),
                    SubType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Result = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    SetDtm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FirstContractDtm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FirstQuoteDtm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LostDtm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelDtm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelReason = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ResultDtm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConfirmedDtm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExternalId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Address1 = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Address2 = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    State = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    PostalCode = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    DataSourceSystem = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CustomerSortName = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    CustomerFullName = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    County = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Country = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    YearHomeBuilt = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    ApppointmentDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AppointmentTime = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Duration = table.Column<int>(type: "int", nullable: true),
                    ComputedStartDtm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ComputedEndDtm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConfirmationComments = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ConfirmedWith = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Commission1 = table.Column<int>(type: "int", nullable: false),
                    Commission2 = table.Column<int>(type: "int", nullable: false),
                    EmailCustomer = table.Column<bool>(type: "bit", nullable: false),
                    EmailUser1 = table.Column<bool>(type: "bit", nullable: false),
                    EmailUser2 = table.Column<bool>(type: "bit", nullable: false),
                    TextCustomer = table.Column<bool>(type: "bit", nullable: false),
                    EmailCustomerSentDtm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EmailSentUser1Dtm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EmailSentUser2Dtm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TextSentCustomerDtm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Flagged = table.Column<bool>(type: "bit", nullable: false),
                    FlaggedReason = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    FlaggedDueDtm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResultType = table.Column<int>(type: "int", nullable: false),
                    ResultSubType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    SetterId = table.Column<long>(type: "bigint", nullable: true),
                    AssingedToUser1Id = table.Column<long>(type: "bigint", nullable: true),
                    AssingedToUser2Id = table.Column<long>(type: "bigint", nullable: true),
                    ContactId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_Appointments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Appointments_AbpUsers_AssingedToUser1Id",
                        column: x => x.AssingedToUser1Id,
                        principalTable: "AbpUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Appointments_AbpUsers_AssingedToUser2Id",
                        column: x => x.AssingedToUser2Id,
                        principalTable: "AbpUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Appointments_AbpUsers_SetterId",
                        column: x => x.SetterId,
                        principalTable: "AbpUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Appointments_Contacts_ContactId",
                        column: x => x.ContactId,
                        principalTable: "Contacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Appointments_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_AssingedToUser1Id",
                table: "Appointments",
                column: "AssingedToUser1Id");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_AssingedToUser2Id",
                table: "Appointments",
                column: "AssingedToUser2Id");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_ContactId",
                table: "Appointments",
                column: "ContactId");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_OpportunityId",
                table: "Appointments",
                column: "OpportunityId");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_SetterId",
                table: "Appointments",
                column: "SetterId");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_TenantId",
                table: "Appointments",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Appointments");
        }
    }
}
