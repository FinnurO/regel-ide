using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RegelIde.Data.Migrasjoner
{
    /// <summary>
    /// [Ny, barnehagedemoen PR 2, docs/17 §5.3 alternativ C og §12, Johanns avgjørelser 2026-12-02] Mastertjenester: <c>virksomhet_id</c> blir
    /// valgfri (NULL = samlenivå), <c>tjenestenivaa</c> (alle eksisterende rader blir «instans» via standardverdien), <c>gjelder_forvaltningsniva</c>
    /// (kode i KL-FORVALTNINGSNIVA, bare på master), <c>master_tjeneste_id</c> (bare på instans), <c>godkjenning</c>, <c>oppdagelses_kilde</c> og
    /// <c>kjente_hull</c>. Tillegg til docs/17: <c>tjeneste_premisser</c> kobler tjenesten til strukturkantene i rollene ansvarlig, klageinstans og
    /// deltaker. <c>Down</c> nekter når det finnes mastertjenester (de kan ikke uttrykkes uten kolonnene).
    /// </summary>
    public partial class MastertjenesteOgPremisser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "virksomhet_id",
                table: "tjenester",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "gjelder_forvaltningsniva",
                table: "tjenester",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "godkjenning",
                table: "tjenester",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<List<string>>(
                name: "kjente_hull",
                table: "tjenester",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<Guid>(
                name: "master_tjeneste_id",
                table: "tjenester",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "oppdagelses_kilde",
                table: "tjenester",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tjenestenivaa",
                table: "tjenester",
                type: "text",
                nullable: false,
                defaultValue: "instans");

            migrationBuilder.CreateTable(
                name: "tjeneste_premisser",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tjeneste_id = table.Column<Guid>(type: "uuid", nullable: false),
                    strukturkant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    rolle = table.Column<string>(type: "text", nullable: false),
                    rekkefolge = table.Column<int>(type: "integer", nullable: false),
                    opprettet_av = table.Column<string>(type: "text", nullable: false),
                    opprettet_tidspunkt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("tjeneste_premisser_pkey", x => x.Id);
                    table.CheckConstraint("ck_tjeneste_premisser_rolle", "rolle IN ('ansvarlig', 'klageinstans', 'deltaker')");
                    table.ForeignKey(
                        name: "FK_tjeneste_premisser_strukturkanter_strukturkant_id",
                        column: x => x.strukturkant_id,
                        principalTable: "strukturkanter",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tjeneste_premisser_tjenester_tjeneste_id",
                        column: x => x.tjeneste_id,
                        principalTable: "tjenester",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_tjenester_master",
                table: "tjenester",
                column: "master_tjeneste_id",
                filter: "master_tjeneste_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_tjenester_nivaa_type",
                table: "tjenester",
                columns: new[] { "tjenestenivaa", "gjelder_forvaltningsniva" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_tjenester_godkjenning",
                table: "tjenester",
                sql: "godkjenning IS NULL OR godkjenning IN ('godkjent', 'faglig_vurdert', 'maskinelt_foreslatt', 'manuelt_foreslatt', 'avvist')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_tjenester_nivaa_konsistens",
                table: "tjenester",
                sql: "(tjenestenivaa = 'master' AND virksomhet_id IS NULL AND gjelder_forvaltningsniva IS NOT NULL AND master_tjeneste_id IS NULL) OR (tjenestenivaa = 'instans' AND virksomhet_id IS NOT NULL AND gjelder_forvaltningsniva IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_tjenester_tjenestenivaa",
                table: "tjenester",
                sql: "tjenestenivaa IN ('master', 'instans')");

            migrationBuilder.CreateIndex(
                name: "ix_tjeneste_premisser_kant",
                table: "tjeneste_premisser",
                column: "strukturkant_id");

            migrationBuilder.CreateIndex(
                name: "ux_tjeneste_premisser",
                table: "tjeneste_premisser",
                columns: new[] { "tjeneste_id", "strukturkant_id", "rolle" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_tjenester_tjenester_master_tjeneste_id",
                table: "tjenester",
                column: "master_tjeneste_id",
                principalTable: "tjenester",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                DECLARE v_antall int;
                BEGIN
                  SELECT count(*) INTO v_antall FROM tjenester WHERE tjenestenivaa = 'master';
                  IF v_antall > 0 THEN
                    RAISE EXCEPTION 'Barnehagedemoen PR 2 Down: % mastertjeneste(r) finnes. Slett dem først.', v_antall;
                  END IF;
                END $$;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_tjenester_tjenester_master_tjeneste_id",
                table: "tjenester");

            migrationBuilder.DropTable(
                name: "tjeneste_premisser");

            migrationBuilder.DropIndex(
                name: "ix_tjenester_master",
                table: "tjenester");

            migrationBuilder.DropIndex(
                name: "ix_tjenester_nivaa_type",
                table: "tjenester");

            migrationBuilder.DropCheckConstraint(
                name: "ck_tjenester_godkjenning",
                table: "tjenester");

            migrationBuilder.DropCheckConstraint(
                name: "ck_tjenester_nivaa_konsistens",
                table: "tjenester");

            migrationBuilder.DropCheckConstraint(
                name: "ck_tjenester_tjenestenivaa",
                table: "tjenester");

            migrationBuilder.DropColumn(
                name: "gjelder_forvaltningsniva",
                table: "tjenester");

            migrationBuilder.DropColumn(
                name: "godkjenning",
                table: "tjenester");

            migrationBuilder.DropColumn(
                name: "kjente_hull",
                table: "tjenester");

            migrationBuilder.DropColumn(
                name: "master_tjeneste_id",
                table: "tjenester");

            migrationBuilder.DropColumn(
                name: "oppdagelses_kilde",
                table: "tjenester");

            migrationBuilder.DropColumn(
                name: "tjenestenivaa",
                table: "tjenester");

            migrationBuilder.AlterColumn<Guid>(
                name: "virksomhet_id",
                table: "tjenester",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
