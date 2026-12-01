using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentHub.Web.Migrations
{
    /// <inheritdoc />
    public partial class TehnologijeMaterijaliSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "JeObrisan",
                table: "Projekti",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Materijali",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjektId = table.Column<int>(type: "INTEGER", nullable: false),
                    Tip = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Url = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    NazivDatoteke = table.Column<string>(type: "TEXT", maxLength: 255, nullable: true),
                    Redoslijed = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Materijali", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Materijali_Projekti_ProjektId",
                        column: x => x.ProjektId,
                        principalTable: "Projekti",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Tehnologije",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Naziv = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tehnologije", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProjektTehnologije",
                columns: table => new
                {
                    ProjektId = table.Column<int>(type: "INTEGER", nullable: false),
                    TehnologijaId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjektTehnologije", x => new { x.ProjektId, x.TehnologijaId });
                    table.ForeignKey(
                        name: "FK_ProjektTehnologije_Projekti_ProjektId",
                        column: x => x.ProjektId,
                        principalTable: "Projekti",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjektTehnologije_Tehnologije_TehnologijaId",
                        column: x => x.TehnologijaId,
                        principalTable: "Tehnologije",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Materijali_ProjektId",
                table: "Materijali",
                column: "ProjektId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjektTehnologije_TehnologijaId",
                table: "ProjektTehnologije",
                column: "TehnologijaId");

            migrationBuilder.CreateIndex(
                name: "IX_Tehnologije_Naziv",
                table: "Tehnologije",
                column: "Naziv",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Materijali");

            migrationBuilder.DropTable(
                name: "ProjektTehnologije");

            migrationBuilder.DropTable(
                name: "Tehnologije");

            migrationBuilder.DropColumn(
                name: "JeObrisan",
                table: "Projekti");
        }
    }
}
