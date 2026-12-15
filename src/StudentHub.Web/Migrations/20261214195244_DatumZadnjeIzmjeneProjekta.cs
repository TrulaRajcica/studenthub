using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentHub.Web.Migrations
{
    /// <inheritdoc />
    public partial class DatumZadnjeIzmjeneProjekta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DatumZadnjeIzmjene",
                table: "Projekti",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DatumZadnjeIzmjene",
                table: "Projekti");
        }
    }
}
