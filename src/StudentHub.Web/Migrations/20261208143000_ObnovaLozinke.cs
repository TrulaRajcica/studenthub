using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentHub.Web.Migrations
{
    /// <inheritdoc />
    public partial class ObnovaLozinke : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ZahtjeviZaObnovuLozinke",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KorisnikId = table.Column<int>(type: "INTEGER", nullable: false),
                    TokenHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    DatumKreiranja = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DatumIsteka = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DatumKoristenja = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ZahtjeviZaObnovuLozinke", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ZahtjeviZaObnovuLozinke_Korisnici_KorisnikId",
                        column: x => x.KorisnikId,
                        principalTable: "Korisnici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ZahtjeviZaObnovuLozinke_KorisnikId",
                table: "ZahtjeviZaObnovuLozinke",
                column: "KorisnikId");

            migrationBuilder.CreateIndex(
                name: "IX_ZahtjeviZaObnovuLozinke_TokenHash",
                table: "ZahtjeviZaObnovuLozinke",
                column: "TokenHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ZahtjeviZaObnovuLozinke");
        }
    }
}
