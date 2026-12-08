using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RegelIde.Data.Migrasjoner
{
    /// <summary>[Ny, #503, prosjekteierens klarsignal 2026-12-08] Bare CHECK-ene: hjemmelsstatusen «opphevet_for_nye_tilfeller» (med samme krav
    /// til bevis som «opphevet») og funnundertypen med samme navn. Ingen data endres.</summary>
    public partial class OpphevetForNyeTilfeller : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_hjemmelsstatus_oppheving",
                table: "hjemmelsstatus");

            migrationBuilder.DropCheckConstraint(
                name: "ck_hjemmelsstatus_status",
                table: "hjemmelsstatus");

            migrationBuilder.DropCheckConstraint(
                name: "ck_funn_undertype",
                table: "funn");

            migrationBuilder.AddCheckConstraint(
                name: "ck_hjemmelsstatus_oppheving",
                table: "hjemmelsstatus",
                sql: "status NOT IN ('opphevet', 'viderefort', 'videreforing_utlopt', 'erstattet', 'gjenstandslos', 'opphevet_for_nye_tilfeller') OR (bevistrinn IS NOT NULL AND opphevet_av_sitat IS NOT NULL AND opphevet_av_eid IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_hjemmelsstatus_status",
                table: "hjemmelsstatus",
                sql: "status IN ('aktiv', 'opphevet', 'opphevet_bestemmelse', 'viderefort', 'videreforing_utlopt', 'erstattet', 'gjenstandslos', 'ukjent', 'opphevet_for_nye_tilfeller')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_funn_undertype",
                table: "funn",
                sql: "undertype IS NULL OR (kategori = 'utgatt_aktor' AND undertype IN ('nedlagt_aktor', 'utgatt_navn', 'avgiverformel')) OR (kategori = 'uklarhet_hull' AND undertype IN ('hull', 'upresis_henvisning', 'publiseringsfeil_kilde')) OR (kategori = 'hjemmel_opphevet' AND undertype IN ('hjemmel_opphevet', 'blandede_hjemler', 'uavklart', 'videreforing_utlopt', 'gjenstandslos', 'opphevet_for_nye_tilfeller'))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_hjemmelsstatus_oppheving",
                table: "hjemmelsstatus");

            migrationBuilder.DropCheckConstraint(
                name: "ck_hjemmelsstatus_status",
                table: "hjemmelsstatus");

            migrationBuilder.DropCheckConstraint(
                name: "ck_funn_undertype",
                table: "funn");

            migrationBuilder.AddCheckConstraint(
                name: "ck_hjemmelsstatus_oppheving",
                table: "hjemmelsstatus",
                sql: "status NOT IN ('opphevet', 'viderefort', 'videreforing_utlopt', 'erstattet', 'gjenstandslos') OR (bevistrinn IS NOT NULL AND opphevet_av_sitat IS NOT NULL AND opphevet_av_eid IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_hjemmelsstatus_status",
                table: "hjemmelsstatus",
                sql: "status IN ('aktiv', 'opphevet', 'opphevet_bestemmelse', 'viderefort', 'videreforing_utlopt', 'erstattet', 'gjenstandslos', 'ukjent')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_funn_undertype",
                table: "funn",
                sql: "undertype IS NULL OR (kategori = 'utgatt_aktor' AND undertype IN ('nedlagt_aktor', 'utgatt_navn', 'avgiverformel')) OR (kategori = 'uklarhet_hull' AND undertype IN ('hull', 'upresis_henvisning', 'publiseringsfeil_kilde')) OR (kategori = 'hjemmel_opphevet' AND undertype IN ('hjemmel_opphevet', 'blandede_hjemler', 'uavklart', 'videreforing_utlopt', 'gjenstandslos'))");
        }
    }
}
