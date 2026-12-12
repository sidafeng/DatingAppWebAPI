using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DatingWebAPI.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountBlocks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountBlocks",
                columns: table => new
                {
                    BlockerAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BlockedAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountBlocks", x => new { x.BlockerAccountId, x.BlockedAccountId });
                    table.CheckConstraint("CK_AccountBlocks_DifferentAccounts", "[BlockerAccountId] <> [BlockedAccountId]");
                    table.ForeignKey(
                        name: "FK_AccountBlocks_Accounts_BlockedAccountId",
                        column: x => x.BlockedAccountId,
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK_AccountBlocks_Accounts_BlockerAccountId",
                        column: x => x.BlockerAccountId,
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountBlocks_BlockedAccountId",
                table: "AccountBlocks",
                column: "BlockedAccountId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountBlocks");
        }
    }
}
