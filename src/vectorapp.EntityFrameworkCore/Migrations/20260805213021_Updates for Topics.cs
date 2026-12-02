using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class UpdatesforTopics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AgentTopics",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: true),
                    TopicName = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IntentDescription = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AgentHandlerType = table.Column<int>(type: "int", nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    RagScoptTags = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DatasetId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_AgentTopics", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AgentTopics_Datasets_DatasetId",
                        column: x => x.DatasetId,
                        principalTable: "Datasets",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AgentTopicVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: true),
                    Version = table.Column<int>(type: "int", nullable: false),
                    FlowDefinition = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TopicVersionStatus = table.Column<int>(type: "int", nullable: false),
                    PublishedDtm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AgentTopicId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DatasetId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PublishedUserId = table.Column<long>(type: "bigint", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorUserId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgentTopicVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AgentTopicVersions_AbpUsers_PublishedUserId",
                        column: x => x.PublishedUserId,
                        principalTable: "AbpUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AgentTopicVersions_AgentTopics_AgentTopicId",
                        column: x => x.AgentTopicId,
                        principalTable: "AgentTopics",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AgentTopicVersions_Datasets_DatasetId",
                        column: x => x.DatasetId,
                        principalTable: "Datasets",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AgentTopics_DatasetId",
                table: "AgentTopics",
                column: "DatasetId");

            migrationBuilder.CreateIndex(
                name: "IX_AgentTopics_TenantId",
                table: "AgentTopics",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_AgentTopicVersions_AgentTopicId",
                table: "AgentTopicVersions",
                column: "AgentTopicId");

            migrationBuilder.CreateIndex(
                name: "IX_AgentTopicVersions_DatasetId",
                table: "AgentTopicVersions",
                column: "DatasetId");

            migrationBuilder.CreateIndex(
                name: "IX_AgentTopicVersions_PublishedUserId",
                table: "AgentTopicVersions",
                column: "PublishedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AgentTopicVersions_TenantId",
                table: "AgentTopicVersions",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AgentTopicVersions");

            migrationBuilder.DropTable(
                name: "AgentTopics");
        }
    }
}
