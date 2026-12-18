using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RegelIde.Data.Migrasjoner
{
    /// <summary>[Ny, oppdraget 2026-12-18 «tagg alt», docs/39 §3] Taggens kilde (manuell | fasit | monster | ki | forekomst) og detaljen bak den
    /// (oppdagelseskilden eller forekomsten). Eksisterende rader får NULL («ikke registrert»): kilden ble ikke lagret da de ble laget, og den
    /// gjettes ikke (CLAUDE.md §8). Ingen rader endres.</summary>
    public partial class TaggProveniens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "kilde",
                table: "tekst_tagger",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "kilde_detalj",
                table: "tekst_tagger",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_tekst_tagger_kilde",
                table: "tekst_tagger",
                column: "kilde");

            migrationBuilder.AddCheckConstraint(
                name: "ck_tekst_tagger_kilde",
                table: "tekst_tagger",
                sql: "kilde IS NULL OR kilde IN ('manuell', 'fasit', 'monster', 'ki', 'forekomst')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_tekst_tagger_kilde",
                table: "tekst_tagger");

            migrationBuilder.DropCheckConstraint(
                name: "ck_tekst_tagger_kilde",
                table: "tekst_tagger");

            migrationBuilder.DropColumn(
                name: "kilde",
                table: "tekst_tagger");

            migrationBuilder.DropColumn(
                name: "kilde_detalj",
                table: "tekst_tagger");
        }
    }
}
