using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentHub.Web.Migrations
{
    /// <inheritdoc />
    public partial class SoftDeleteOdgovora : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DatumBrisanja",
                table: "OdgovoriNaFeedback",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "JeObrisan",
                table: "OdgovoriNaFeedback",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DatumBrisanja",
                table: "OdgovoriNaFeedback");

            migrationBuilder.DropColumn(
                name: "JeObrisan",
                table: "OdgovoriNaFeedback");
        }
    }
}
