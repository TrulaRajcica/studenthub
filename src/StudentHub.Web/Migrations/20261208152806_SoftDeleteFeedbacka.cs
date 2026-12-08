using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentHub.Web.Migrations
{
    /// <inheritdoc />
    public partial class SoftDeleteFeedbacka : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Feedbackovi_ProjektId_AutorId",
                table: "Feedbackovi");

            migrationBuilder.AddColumn<DateTime>(
                name: "DatumBrisanja",
                table: "Feedbackovi",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "JeObrisan",
                table: "Feedbackovi",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Feedbackovi_ProjektId_AutorId",
                table: "Feedbackovi",
                columns: new[] { "ProjektId", "AutorId" },
                unique: true,
                filter: "\"JeObrisan\" = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Feedbackovi_ProjektId_AutorId",
                table: "Feedbackovi");

            migrationBuilder.DropColumn(
                name: "DatumBrisanja",
                table: "Feedbackovi");

            migrationBuilder.DropColumn(
                name: "JeObrisan",
                table: "Feedbackovi");

            migrationBuilder.CreateIndex(
                name: "IX_Feedbackovi_ProjektId_AutorId",
                table: "Feedbackovi",
                columns: new[] { "ProjektId", "AutorId" },
                unique: true);
        }
    }
}
