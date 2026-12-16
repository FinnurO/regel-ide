using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RegelIde.Data.Migrasjoner
{
    /// <summary>[Ny, pilot sykt barn, prosjekteierens avgjørelse 2026-12-11] vilkar.virksomhet_id blir nullbar (NULL = samlenivå, vilkår på
    /// en mastertjeneste, docs/17 §5.3) og vilkar.oppdagelses_kilde legges til (nøkkelen fasitimporten er idempotent på, og nøkkelen i
    /// presisjonsregisteret). Eksisterende rader beholder eieren. FK-en beholder ON DELETE CASCADE (satt eksplisitt i RegelIdeDbContext).</summary>
    public partial class VilkarSamleniva : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "virksomhet_id",
                table: "vilkar",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "oppdagelses_kilde",
                table: "vilkar",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_vilkar_oppdagelses_kilde",
                table: "vilkar",
                column: "oppdagelses_kilde");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_vilkar_oppdagelses_kilde",
                table: "vilkar");

            migrationBuilder.DropColumn(
                name: "oppdagelses_kilde",
                table: "vilkar");

            migrationBuilder.AlterColumn<Guid>(
                name: "virksomhet_id",
                table: "vilkar",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
