using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class Addedoutbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TextMessageOutbox",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: true),
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConversionId = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    TextMessageTemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OutboxPriority = table.Column<int>(type: "int", nullable: false),
                    OutboxStatus = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SentDtm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ScheduleDeliveryDtm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MediaCount = table.Column<int>(type: "int", nullable: false),
                    Media1 = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Media2 = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Media3 = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Media4 = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Media5 = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Media6 = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Media7 = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Media8 = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Media9 = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Media10 = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    NextRetryDtm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    RelatedType = table.Column<int>(type: "int", nullable: false),
                    ThreadId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RelatedId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    table.PrimaryKey("PK_TextMessageOutbox", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TextMessageOutbox_Connections_ConnectionId",
                        column: x => x.ConnectionId,
                        principalTable: "Connections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TextMessageOutbox_ConnectionId",
                table: "TextMessageOutbox",
                column: "ConnectionId");

            migrationBuilder.CreateIndex(
                name: "IX_TextMessageOutbox_TenantId",
                table: "TextMessageOutbox",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TextMessageOutbox");
        }
    }
}
