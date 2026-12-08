using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RegelIde.Data.Migrasjoner
{
    /// <summary>[Ny, #504 (a), prosjekteierens klarsignal 2026-12-08] Bare CHECK-en for rollen: «ikke_nevnt» (en lov i basedOn som hjemmelsteksten
    /// ikke nevner). Ingen data endres. Laget på nytt oppå #503 (OpphevetForNyeTilfeller).</summary>
    public partial class RolleIkkeNevnt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_hjemmelsstatus_rolle",
                table: "hjemmelsstatus");

            migrationBuilder.AddCheckConstraint(
                name: "ck_hjemmelsstatus_rolle",
                table: "hjemmelsstatus",
                sql: "rolle IS NULL OR rolle IN ('materiell', 'kompetanseledd', 'overgangsgrunnlag', 'gjenstand', 'ikke_nevnt')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_hjemmelsstatus_rolle",
                table: "hjemmelsstatus");

            migrationBuilder.AddCheckConstraint(
                name: "ck_hjemmelsstatus_rolle",
                table: "hjemmelsstatus",
                sql: "rolle IS NULL OR rolle IN ('materiell', 'kompetanseledd', 'overgangsgrunnlag', 'gjenstand')");
        }
    }
}
