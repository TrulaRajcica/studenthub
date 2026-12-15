using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentHub.Web.Migrations
{
    /// <inheritdoc />
    public partial class PrivatnostProfila : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // defaultValue vrijedi samo za vec postojece retke; novi korisnici dobivaju vrijednosti iz Korisnik.cs.
            migrationBuilder.AddColumn<string>(
                name: "VidljivostEmaila",
                table: "Korisnici",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "SamoPrijavljeni");

            migrationBuilder.AddColumn<string>(
                name: "VidljivostProfila",
                table: "Korisnici",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "Javno");

            migrationBuilder.AddColumn<string>(
                name: "VidljivostProjekata",
                table: "Korisnici",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "Javno");

            migrationBuilder.AddColumn<string>(
                name: "VidljivostVjestina",
                table: "Korisnici",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "Javno");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "VidljivostEmaila",
                table: "Korisnici");

            migrationBuilder.DropColumn(
                name: "VidljivostProfila",
                table: "Korisnici");

            migrationBuilder.DropColumn(
                name: "VidljivostProjekata",
                table: "Korisnici");

            migrationBuilder.DropColumn(
                name: "VidljivostVjestina",
                table: "Korisnici");
        }
    }
}
