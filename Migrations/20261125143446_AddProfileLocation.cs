using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace DatingWebAPI.Migrations
{
    /// <inheritdoc />
    public partial class AddProfileLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Point>(
                name: "Location",
                table: "Profiles",
                type: "geography",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE [Profiles]
                SET [Location] =
                    CASE
                        WHEN [Latitude] BETWEEN -90 AND 90
                            AND [Longitude] BETWEEN -180 AND 180
                        THEN geography::Point([Latitude], [Longitude], 4326)
                        ELSE NULL
                    END
                WHERE [Location] IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Location",
                table: "Profiles");
        }
    }
}
