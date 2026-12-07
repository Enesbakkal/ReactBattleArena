using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReactBattleArena.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTeamPowerSum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MemberCount",
                table: "Teams",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PowerSum",
                table: "Teams",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Teams_MemberCount_PowerSum",
                table: "Teams",
                columns: new[] { "MemberCount", "PowerSum" });

            // Yeni kolonlar default 0 gelir. Var olan takımların üye sayısı ve güç toplamı
            // TeamMembers + Characters üzerinden bir kez yazılır. Add/Remove henüz bu kolonları güncellemez.
            migrationBuilder.Sql("""
                UPDATE t
                SET t.MemberCount = s.MemberCount,
                    t.PowerSum = s.PowerSum
                FROM Teams t
                INNER JOIN (
                    SELECT m.TeamId,
                           COUNT(*) AS MemberCount,
                           SUM(c.BaseHealth + c.BaseAttack + c.BaseTechnique) AS PowerSum
                    FROM TeamMembers m
                    INNER JOIN Characters c ON c.Id = m.CharacterId
                    GROUP BY m.TeamId
                ) s ON s.TeamId = t.Id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Teams_MemberCount_PowerSum",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "MemberCount",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "PowerSum",
                table: "Teams");
        }
    }
}
