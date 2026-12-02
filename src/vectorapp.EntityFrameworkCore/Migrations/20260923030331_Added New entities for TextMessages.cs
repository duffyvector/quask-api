using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddedNewentitiesforTextMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CommunicationThreads",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: true),
                    ContactPhoneNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    LastMessageDtm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MessageTemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ContactId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ContactInformationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_CommunicationThreads", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommunicationThreads_ContactInformations_ContactInformationId",
                        column: x => x.ContactInformationId,
                        principalTable: "ContactInformations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CommunicationThreads_Contacts_ContactId",
                        column: x => x.ContactId,
                        principalTable: "Contacts",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CommunicationThreads_MessageTemplates_MessageTemplateId",
                        column: x => x.MessageTemplateId,
                        principalTable: "MessageTemplates",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "MessagingEndpoints",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AccountSid = table.Column<string>(type: "nvarchar(36)", maxLength: 36, nullable: false),
                    MessagingServiceSid = table.Column<string>(type: "nvarchar(36)", maxLength: 36, nullable: true),
                    CredentialReference = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_MessagingEndpoints", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TextMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: true),
                    AuthorType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ClientRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DispatchStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ScheduleForDtm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    OccurredAtDtm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DeliveredAtDtm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AttachmentsJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DispatchError = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Sid = table.Column<string>(type: "nvarchar(36)", maxLength: 36, nullable: true),
                    AccountSid = table.Column<string>(type: "nvarchar(36)", maxLength: 36, nullable: true),
                    MessagingServiceSid = table.Column<string>(type: "nvarchar(36)", maxLength: 36, nullable: true),
                    FromNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ToNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Direction = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    NumSegments = table.Column<int>(type: "int", nullable: false),
                    NumMedia = table.Column<int>(type: "int", nullable: false),
                    SentDtm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ErrorCode = table.Column<int>(type: "int", nullable: false),
                    ErrorMessage = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PriceUnit = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    CommunicationThreadId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SenderUserId = table.Column<long>(type: "bigint", nullable: true),
                    MessageTemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorUserId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TextMessages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TextMessages_AbpUsers_SenderUserId",
                        column: x => x.SenderUserId,
                        principalTable: "AbpUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_TextMessages_CommunicationThreads_CommunicationThreadId",
                        column: x => x.CommunicationThreadId,
                        principalTable: "CommunicationThreads",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_TextMessages_MessageTemplates_MessageTemplateId",
                        column: x => x.MessageTemplateId,
                        principalTable: "MessageTemplates",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CommunicationThreads_ContactId",
                table: "CommunicationThreads",
                column: "ContactId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunicationThreads_ContactInformationId",
                table: "CommunicationThreads",
                column: "ContactInformationId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunicationThreads_MessageTemplateId",
                table: "CommunicationThreads",
                column: "MessageTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunicationThreads_TenantId",
                table: "CommunicationThreads",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_MessagingEndpoints_TenantId",
                table: "MessagingEndpoints",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_TextMessages_CommunicationThreadId",
                table: "TextMessages",
                column: "CommunicationThreadId");

            migrationBuilder.CreateIndex(
                name: "IX_TextMessages_MessageTemplateId",
                table: "TextMessages",
                column: "MessageTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_TextMessages_SenderUserId",
                table: "TextMessages",
                column: "SenderUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TextMessages_TenantId",
                table: "TextMessages",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MessagingEndpoints");

            migrationBuilder.DropTable(
                name: "TextMessages");

            migrationBuilder.DropTable(
                name: "CommunicationThreads");
        }
    }
}
