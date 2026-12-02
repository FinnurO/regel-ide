using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RegelIde.Data.Migrasjoner
{
    /// <summary>
    /// [Ny, issue #508 PR 3, juristrunden J5, prosjekteierens avgjørelse 2026-11-27] Tabellen konverteringslogg: hver endring samlekjøringen
    /// gjør på stedet (nummer fylt inn, peker flyttet, presisering løst på nytt), med gammel og ny verdi, så den kan etterprøves og rulles
    /// tilbake rad for rad. Ingen data flyttes av migrasjonen.
    /// </summary>
    public partial class Konverteringslogg : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "konverteringslogg",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    kjoring_id = table.Column<Guid>(type: "uuid", nullable: false),
                    art = table.Column<string>(type: "text", nullable: false),
                    tabell = table.Column<string>(type: "text", nullable: false),
                    rad_id = table.Column<Guid>(type: "uuid", nullable: false),
                    rettskilde_id = table.Column<Guid>(type: "uuid", nullable: true),
                    eid = table.Column<string>(type: "text", nullable: true),
                    gammel = table.Column<string>(type: "text", nullable: true),
                    ny = table.Column<string>(type: "text", nullable: true),
                    tidspunkt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    bruker = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("konverteringslogg_pkey", x => x.Id);
                    table.CheckConstraint("ck_konverteringslogg_art", "art IN ('nummer', 'hjemmel_peker', 'referanse_peker', 'presisering')");
                });

            migrationBuilder.CreateIndex(
                name: "ix_konverteringslogg_kjoring",
                table: "konverteringslogg",
                column: "kjoring_id");

            migrationBuilder.CreateIndex(
                name: "ix_konverteringslogg_rad",
                table: "konverteringslogg",
                columns: new[] { "tabell", "rad_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "konverteringslogg");
        }
    }
}
