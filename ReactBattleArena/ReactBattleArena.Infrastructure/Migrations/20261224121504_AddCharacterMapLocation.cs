using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReactBattleArena.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCharacterMapLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CountryCode",
                table: "Characters",
                type: "nvarchar(2)",
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Latitude",
                table: "Characters",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Longitude",
                table: "Characters",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Characters_CountryCode",
                table: "Characters",
                column: "CountryCode");

            migrationBuilder.CreateIndex(
                name: "IX_Characters_Latitude_Longitude",
                table: "Characters",
                columns: new[] { "Latitude", "Longitude" },
                unique: true,
                filter: "[Latitude] IS NOT NULL AND [Longitude] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Characters_CountryCode",
                table: "Characters");

            migrationBuilder.DropIndex(
                name: "IX_Characters_Latitude_Longitude",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "CountryCode",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "Characters");
        }
    }
}
