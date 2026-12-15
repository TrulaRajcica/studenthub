using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentHub.Web.Migrations
{
    /// <inheritdoc />
    public partial class JednaAktivnaPonuda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Ponude_OglasId_KandidatId",
                table: "Ponude");

            migrationBuilder.CreateIndex(
                name: "IX_Ponude_OglasId_KandidatId",
                table: "Ponude",
                columns: new[] { "OglasId", "KandidatId" },
                unique: true,
                filter: "\"Status\" = 'NaCekanju'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Ponude_OglasId_KandidatId",
                table: "Ponude");

            migrationBuilder.CreateIndex(
                name: "IX_Ponude_OglasId_KandidatId",
                table: "Ponude",
                columns: new[] { "OglasId", "KandidatId" },
                unique: true);
        }
    }
}
