using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DatingWebAPI.Migrations
{
    /// <inheritdoc />
    public partial class AddUploadedProfilePhotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContentType",
                table: "ProfilePhotos",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "ImageData",
                table: "ProfilePhotos",
                type: "varbinary(max)",
                maxLength: 5242880,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContentType",
                table: "ProfilePhotos");

            migrationBuilder.DropColumn(
                name: "ImageData",
                table: "ProfilePhotos");
        }
    }
}
