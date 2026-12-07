using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RegelIde.Data.Migrasjoner
{
    /// <summary>
    /// [Ny, KI-aktørsveipet, prosjekteierens avgjørelse 2026-12-07] <c>virksomheter.godkjenning</c> (samme ordliste som strukturkantene) og
    /// <c>virksomheter.oppdagelses_kilde</c>. Alle rader som finnes, fylles som <c>godkjent</c> (standardverdien): de var i katalogen og i
    /// «Kvalitetssikret» før, og det endres ikke stille. Kilden fylles fra det som kan kontrolleres, aldri gjettet ut fra navnet:
    /// <list type="bullet">
    /// <item><c>manuell</c> når proveniensen har en «opprettet»-rad for aktøren skrevet av et menneske (ikke <c>seed:</c> eller <c>migrasjon</c>);</item>
    /// <item><c>monster:livslop</c> for de nedlagte departementene (<c>livsstatus = 'nedlagt'</c>), som livsløpet opprettet (docs/33 §5.9);</item>
    /// <item><c>seed</c> for resten: seedene og eldre importer uten proveniens.</item>
    /// </list>
    /// Forvaltningsnivået røres ikke (docs/20 §7.2).
    /// </summary>
    public partial class VirksomhetGodkjenning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ADD COLUMN IF NOT EXISTS (samme mønster som NedlagteAktorerOgEndringsmarkor): testene som migrerer til et historisk punkt, legger
            // senere kolonner til med HistoriskSkjema og migrerer videre etterpå.
            migrationBuilder.Sql("""
                ALTER TABLE virksomheter ADD COLUMN IF NOT EXISTS godkjenning text NOT NULL DEFAULT 'godkjent';
                ALTER TABLE virksomheter ADD COLUMN IF NOT EXISTS oppdagelses_kilde text;
                """);

            migrationBuilder.Sql("""
                UPDATE virksomheter v SET oppdagelses_kilde = CASE
                    WHEN v.livsstatus = 'nedlagt' THEN 'monster:livslop'
                    WHEN EXISTS (SELECT 1 FROM proveniens p WHERE p.entitet_type = 'virksomhet' AND p.entitet_id = v."Id" AND p.handling = 'opprettet'
                                 AND p.endret_av NOT LIKE 'seed%' AND p.endret_av NOT LIKE 'migrasjon%') THEN 'manuell'
                    ELSE 'seed' END
                WHERE v.oppdagelses_kilde IS NULL;
                """);

            migrationBuilder.Sql("""
                ALTER TABLE virksomheter DROP CONSTRAINT IF EXISTS ck_virksomheter_godkjenning;
                ALTER TABLE virksomheter ADD CONSTRAINT ck_virksomheter_godkjenning
                    CHECK (godkjenning IN ('maskinelt_foreslatt', 'manuelt_foreslatt', 'faglig_vurdert', 'godkjent', 'avvist'));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_virksomheter_godkjenning",
                table: "virksomheter");

            migrationBuilder.DropColumn(
                name: "godkjenning",
                table: "virksomheter");

            migrationBuilder.DropColumn(
                name: "oppdagelses_kilde",
                table: "virksomheter");
        }
    }
}
