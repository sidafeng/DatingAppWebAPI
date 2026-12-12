using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DatingWebAPI.Migrations
{
    /// <inheritdoc />
    public partial class AddActivityHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ActivityEntries",
                columns: table => new
                {
                    ActivityEntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RelatedAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    SourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityEntries", x => x.ActivityEntryId);
                    table.ForeignKey(
                        name: "FK_ActivityEntries_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK_ActivityEntries_Accounts_RelatedAccountId",
                        column: x => x.RelatedAccountId,
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActivityEntries_AccountId_Kind_SourceId_RelatedAccountId",
                table: "ActivityEntries",
                columns: new[] { "AccountId", "Kind", "SourceId", "RelatedAccountId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActivityEntries_AccountId_OccurredAtUtc_ActivityEntryId",
                table: "ActivityEntries",
                columns: new[] { "AccountId", "OccurredAtUtc", "ActivityEntryId" });

            migrationBuilder.CreateIndex(
                name: "IX_ActivityEntries_RelatedAccountId",
                table: "ActivityEntries",
                column: "RelatedAccountId");
            migrationBuilder.Sql("""
                INSERT INTO ActivityEntries (ActivityEntryId, AccountId, RelatedAccountId, Kind, SourceId, MatchId, ConversationId, OccurredAtUtc)
                SELECT NEWID(), FromAccountId, ToAccountId, 1, NEWID(), NULL, NULL, CreatedAtUtc FROM ProfileLikes;

                INSERT INTO ActivityEntries (ActivityEntryId, AccountId, RelatedAccountId, Kind, SourceId, MatchId, ConversationId, OccurredAtUtc)
                SELECT NEWID(), participants.OwnerId, participants.OtherId, 2, m.NotificationId, m.MatchId, NULL, COALESCE(m.NotificationCreatedAtUtc, m.CreatedAtUtc)
                FROM Matches m CROSS APPLY (VALUES (m.Account1Id, m.Account2Id), (m.Account2Id, m.Account1Id)) participants(OwnerId, OtherId);

                INSERT INTO ActivityEntries (ActivityEntryId, AccountId, RelatedAccountId, Kind, SourceId, MatchId, ConversationId, OccurredAtUtc)
                SELECT NEWID(), CASE WHEN c.Account1Id = m.SenderAccountId THEN c.Account2Id ELSE c.Account1Id END, m.SenderAccountId, 3, m.MessageId, NULL, c.ConversationId, m.SentAtUtc
                FROM Messages m JOIN Conversations c ON c.ConversationId = m.ConversationId
                WHERE c.Account1Id IS NOT NULL AND c.Account2Id IS NOT NULL AND m.SenderAccountId IN (c.Account1Id, c.Account2Id);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActivityEntries");
        }
    }
}
