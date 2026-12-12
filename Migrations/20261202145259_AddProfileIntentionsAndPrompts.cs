using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DatingWebAPI.Migrations
{
    /// <inheritdoc />
    public partial class AddProfileIntentionsAndPrompts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DatingIntention",
                table: "Profiles",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ProfilePrompts",
                columns: table => new
                {
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Question = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Answer = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProfilePrompts", x => new { x.AccountId, x.Question });
                    table.ForeignKey(
                        name: "FK_ProfilePrompts_Profiles_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Profiles",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProfilePrompts");

            migrationBuilder.DropColumn(
                name: "DatingIntention",
                table: "Profiles");
        }
    }
}
