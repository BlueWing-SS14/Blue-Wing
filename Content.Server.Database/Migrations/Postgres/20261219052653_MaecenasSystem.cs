using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Content.Server.Database.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class MaecenasSystem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "maecenas_personal",
                columns: table => new
                {
                    player_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ghost = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ooc_icon = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ghost_particles = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ghost_hat = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ghost_mask = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maecenas_personal", x => x.player_id);
                    table.ForeignKey(
                        name: "FK_maecenas_personal_player_player_id1",
                        column: x => x.player_id,
                        principalTable: "player",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "maecenas_personal");
        }
    }
}
