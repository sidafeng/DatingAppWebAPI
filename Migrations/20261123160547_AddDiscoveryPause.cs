using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DatingWebAPI.Migrations
{
    /// <inheritdoc />
    public partial class AddDiscoveryPause : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsDiscoveryPaused",
                table: "Profiles",
                type: "bit",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsDiscoveryPaused",
                table: "Profiles");
        }
    }
}
