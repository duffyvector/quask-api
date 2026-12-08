using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vectorapp.Migrations
{
    /// <inheritdoc />
    public partial class AssociateAskAiHistoryWithContact : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ContactId",
                table: "Prompts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProvidedImagesJson",
                table: "Prompts",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "UseWithContact",
                table: "Datasets",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "ContactId",
                table: "ChatSessions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProvidedImagesJson",
                table: "ChatSessions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProvidedImagesJson",
                table: "ChatMessages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Prompts_ContactId",
                table: "Prompts",
                column: "ContactId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatSessions_ContactId",
                table: "ChatSessions",
                column: "ContactId");

            migrationBuilder.AddForeignKey(
                name: "FK_ChatSessions_Contacts_ContactId",
                table: "ChatSessions",
                column: "ContactId",
                principalTable: "Contacts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Prompts_Contacts_ContactId",
                table: "Prompts",
                column: "ContactId",
                principalTable: "Contacts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE [dbo].[GetContactMetrics]
	@Id UNIQUEIDENTIFIER,
	@TenantId INT = NULL
AS
BEGIN
	SET NOCOUNT ON;

	SELECT
		c.Id,
		COALESCE(x.NumOpportunities, 0) AS NumOpportunities,
		COALESCE(y.NumAppointments, 0) AS NumAppointments,
		0 AS NumQuotes,
		0 AS NumContracts,
		0 AS NumServices,
		0 AS NumAttachments,
		0 AS NumEmails,
		0 AS NumTextMessages,
		COALESCE(s.NumAgentHistory, 0) + COALESCE(p.NumAgentHistory, 0) AS NumAgentHistory
	FROM Contacts c
	LEFT JOIN
	(
		SELECT o.ContactId, COUNT(*) AS NumOpportunities
		FROM Opportunities o
		WHERE o.IsDeleted = 0 AND o.ContactId = @Id
		  AND ((@TenantId IS NULL AND o.TenantId IS NULL) OR o.TenantId = @TenantId)
		GROUP BY o.ContactId
	) x ON x.ContactId = c.Id
	LEFT JOIN
	(
		SELECT a.ContactId, COUNT(*) AS NumAppointments
		FROM Appointments a
		WHERE a.IsDeleted = 0 AND a.ContactId = @Id
		  AND ((@TenantId IS NULL AND a.TenantId IS NULL) OR a.TenantId = @TenantId)
		GROUP BY a.ContactId
	) y ON y.ContactId = c.Id
	LEFT JOIN
	(
		SELECT cs.ContactId, COUNT(*) AS NumAgentHistory
		FROM ChatSessions cs
		WHERE cs.IsDeleted = 0 AND cs.ContactId = @Id
		  AND ((@TenantId IS NULL AND cs.TenantId IS NULL) OR cs.TenantId = @TenantId)
		GROUP BY cs.ContactId
	) s ON s.ContactId = c.Id
	LEFT JOIN
	(
		SELECT pr.ContactId, COUNT(*) AS NumAgentHistory
		FROM Prompts pr
		WHERE pr.IsDeleted = 0 AND pr.ContactId = @Id
		  AND ((@TenantId IS NULL AND pr.TenantId IS NULL) OR pr.TenantId = @TenantId)
		GROUP BY pr.ContactId
	) p ON p.ContactId = c.Id
	WHERE c.Id = @Id
	  AND c.IsDeleted = 0
	  AND ((@TenantId IS NULL AND c.TenantId IS NULL) OR c.TenantId = @TenantId);
END
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChatSessions_Contacts_ContactId",
                table: "ChatSessions");

            migrationBuilder.DropForeignKey(
                name: "FK_Prompts_Contacts_ContactId",
                table: "Prompts");

            migrationBuilder.DropIndex(
                name: "IX_Prompts_ContactId",
                table: "Prompts");

            migrationBuilder.DropIndex(
                name: "IX_ChatSessions_ContactId",
                table: "ChatSessions");

            migrationBuilder.DropColumn(
                name: "ContactId",
                table: "Prompts");

            migrationBuilder.DropColumn(
                name: "ProvidedImagesJson",
                table: "Prompts");

            migrationBuilder.DropColumn(
                name: "UseWithContact",
                table: "Datasets");

            migrationBuilder.DropColumn(
                name: "ContactId",
                table: "ChatSessions");

            migrationBuilder.DropColumn(
                name: "ProvidedImagesJson",
                table: "ChatSessions");

            migrationBuilder.DropColumn(
                name: "ProvidedImagesJson",
                table: "ChatMessages");
        }
    }
}
