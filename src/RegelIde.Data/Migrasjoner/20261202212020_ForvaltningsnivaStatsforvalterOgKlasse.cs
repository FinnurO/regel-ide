using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RegelIde.Data.Migrasjoner
{
    /// <summary>
    /// [Ny, barnehagedemoen PR 1, Johanns avgjørelse A 2026-12-02] Tre ting, alle på <c>virksomheter.forvaltningsniva</c> (som ER
    /// organisasjonstypen fra docs/17, lest etter docs/20 §0 punkt 2) og kodelista KL-FORVALTNINGSNIVA:
    /// <list type="number">
    /// <item><c>kodeliste_koder.klasse_begrep_id</c>: koden peker på klassen den svarer til. Fylles for kommune (den faste id-en
    /// <see cref="Klasseregler.KommuneKlasseId"/>), fylkeskommune og statsforvalter (klassen med det navnet, bare når det finnes
    /// nøyaktig én gjeldende; ellers står koblingen tom og vises som hull, aldri et gjettet valg).</item>
    /// <item>De ti statsforvalterembetene (<see cref="StatsforvalterOrganisasjonsnumre"/>, samme liste som
    /// <c>Seed/statsforvalter-embetsomrader.json</c>) får nivået «statsforvalter» der det er NULL. Et annet nivå røres ikke.</item>
    /// <item>«regjering», som ikke er en kode i kodelista, rettes til «stat» (Energidepartementet og Justis- og
    /// beredskapsdepartementet i den delte basen 2026-12-02).</item>
    /// </list>
    /// <c>Down</c> fjerner bare kolonnen; datarettingene er riktige uansett og reverseres ikke.
    /// </summary>
    public partial class ForvaltningsnivaStatsforvalterOgKlasse : Migration
    {
        /// <summary>De ti embetene. En test sjekker at lista er lik den i Seed/statsforvalter-embetsomrader.json.</summary>
        public static readonly string[] StatsforvalterOrganisasjonsnumre =
        [
            "974762994", "974761645", "974764067", "974764687", "974763230",
            "967311014", "974764350", "974762501", "974760665", "974761319",
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "klasse_begrep_id",
                table: "kodeliste_koder",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_kodeliste_koder_klasse",
                table: "kodeliste_koder",
                column: "klasse_begrep_id");

            migrationBuilder.AddForeignKey(
                name: "FK_kodeliste_koder_begreper_klasse_begrep_id",
                table: "kodeliste_koder",
                column: "klasse_begrep_id",
                principalTable: "begreper",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            var orgnr = string.Join(", ", StatsforvalterOrganisasjonsnumre.Select(o => $"'{o}'"));
            migrationBuilder.Sql($$"""
                UPDATE virksomheter SET forvaltningsniva = 'stat' WHERE forvaltningsniva = 'regjering';

                UPDATE virksomheter SET forvaltningsniva = 'statsforvalter'
                 WHERE organisasjonsnummer IN ({{orgnr}}) AND forvaltningsniva IS NULL;

                UPDATE kodeliste_koder k SET klasse_begrep_id = b."Id"
                  FROM kodelister l, begreper b
                 WHERE k.kodeliste_id = l."Id" AND l.kode = 'KL-FORVALTNINGSNIVA' AND k.kode = 'kommune'
                   AND b."Id" = '{{Klasseregler.KommuneKlasseId}}';

                UPDATE kodeliste_koder k SET klasse_begrep_id = (
                         SELECT b."Id" FROM begreper b
                          WHERE b.begrepskategori = 'klasse' AND b.term = k.kode AND b.entitetsstatus = 'gjeldende')
                  FROM kodelister l
                 WHERE k.kodeliste_id = l."Id" AND l.kode = 'KL-FORVALTNINGSNIVA' AND k.kode IN ('fylkeskommune', 'statsforvalter')
                   AND (SELECT count(*) FROM begreper b
                         WHERE b.begrepskategori = 'klasse' AND b.term = k.kode AND b.entitetsstatus = 'gjeldende') = 1;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_kodeliste_koder_begreper_klasse_begrep_id",
                table: "kodeliste_koder");

            migrationBuilder.DropIndex(
                name: "ix_kodeliste_koder_klasse",
                table: "kodeliste_koder");

            migrationBuilder.DropColumn(
                name: "klasse_begrep_id",
                table: "kodeliste_koder");
        }
    }
}
