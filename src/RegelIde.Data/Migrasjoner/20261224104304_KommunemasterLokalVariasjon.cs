using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RegelIde.Data.Migrasjoner
{
    /// <inheritdoc />
    public partial class KommunemasterLokalVariasjon : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "lokal_forskrift_hjemmel",
                table: "tjenester",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lokal_pris_form",
                table: "tjenester",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lokal_pris_hjemmel",
                table: "tjenester",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lokal_variasjon_niva",
                table: "tjenester",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "lovpalagt",
                table: "tjenester",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<List<string>>(
                name: "merknader",
                table: "tjenester",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<string>(
                name: "myndighetskilde",
                table: "tjenester",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pliktart",
                table: "tjenester",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "styres_av_lokal_plan",
                table: "tjenester",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<List<string>>(
                name: "ytre_lister",
                table: "tjenester",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.CreateTable(
                name: "tjeneste_avvik",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tjeneste_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "text", nullable: false),
                    tittel = table.Column<string>(type: "text", nullable: false),
                    kilde_url = table.Column<string>(type: "text", nullable: true),
                    dato = table.Column<DateOnly>(type: "date", nullable: true),
                    hjemmel = table.Column<string>(type: "text", nullable: true),
                    utfort_av_virksomhet_id = table.Column<Guid>(type: "uuid", nullable: true),
                    merknad = table.Column<string>(type: "text", nullable: true),
                    oppdagelses_kilde = table.Column<string>(type: "text", nullable: false),
                    godkjenning = table.Column<string>(type: "text", nullable: false, defaultValue: "maskinelt_foreslatt"),
                    entitetsstatus = table.Column<string>(type: "text", nullable: false, defaultValue: "gjeldende"),
                    opprettet_av = table.Column<string>(type: "text", nullable: false),
                    opprettet_tidspunkt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    sist_endret_av = table.Column<string>(type: "text", nullable: true),
                    sist_endret_tidspunkt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("tjeneste_avvik_pkey", x => x.Id);
                    table.CheckConstraint("ck_tjeneste_avvik_godkjenning", "godkjenning IN ('godkjent', 'faglig_vurdert', 'maskinelt_foreslatt', 'manuelt_foreslatt', 'avvist')");
                    table.CheckConstraint("ck_tjeneste_avvik_type", "type IN ('lokal_forskrift', 'egne_vilkar', 'egenbetaling', 'utfort_av_vertskommune', 'annet')");
                    table.ForeignKey(
                        name: "FK_tjeneste_avvik_tjenester_tjeneste_id",
                        column: x => x.tjeneste_id,
                        principalTable: "tjenester",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_tjeneste_avvik_virksomheter_utfort_av_virksomhet_id",
                        column: x => x.utfort_av_virksomhet_id,
                        principalTable: "virksomheter",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_tjenester_lokal_variasjon_niva",
                table: "tjenester",
                sql: "lokal_variasjon_niva IS NULL OR lokal_variasjon_niva IN ('nasjonalt_lik', 'lokalt_skjonn', 'lokal_forskrift_mulig', 'lokal_forskrift_pakrevd')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_tjenester_myndighetskilde",
                table: "tjenester",
                sql: "myndighetskilde IS NULL OR myndighetskilde IN ('lov_direkte', 'forskrift_tillagt', 'delegert_statlig')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_tjenester_pliktart",
                table: "tjenester",
                sql: "pliktart IS NULL OR pliktart IN ('plikt', 'kompetanse', 'tillegg')");

            migrationBuilder.CreateIndex(
                name: "ix_tjeneste_avvik_tjeneste",
                table: "tjeneste_avvik",
                column: "tjeneste_id");

            migrationBuilder.CreateIndex(
                name: "IX_tjeneste_avvik_utfort_av_virksomhet_id",
                table: "tjeneste_avvik",
                column: "utfort_av_virksomhet_id");

            migrationBuilder.CreateIndex(
                name: "ux_tjeneste_avvik_kilde",
                table: "tjeneste_avvik",
                columns: new[] { "tjeneste_id", "oppdagelses_kilde" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tjeneste_avvik");

            migrationBuilder.DropCheckConstraint(
                name: "ck_tjenester_lokal_variasjon_niva",
                table: "tjenester");

            migrationBuilder.DropCheckConstraint(
                name: "ck_tjenester_myndighetskilde",
                table: "tjenester");

            migrationBuilder.DropCheckConstraint(
                name: "ck_tjenester_pliktart",
                table: "tjenester");

            migrationBuilder.DropColumn(
                name: "lokal_forskrift_hjemmel",
                table: "tjenester");

            migrationBuilder.DropColumn(
                name: "lokal_pris_form",
                table: "tjenester");

            migrationBuilder.DropColumn(
                name: "lokal_pris_hjemmel",
                table: "tjenester");

            migrationBuilder.DropColumn(
                name: "lokal_variasjon_niva",
                table: "tjenester");

            migrationBuilder.DropColumn(
                name: "lovpalagt",
                table: "tjenester");

            migrationBuilder.DropColumn(
                name: "merknader",
                table: "tjenester");

            migrationBuilder.DropColumn(
                name: "myndighetskilde",
                table: "tjenester");

            migrationBuilder.DropColumn(
                name: "pliktart",
                table: "tjenester");

            migrationBuilder.DropColumn(
                name: "styres_av_lokal_plan",
                table: "tjenester");

            migrationBuilder.DropColumn(
                name: "ytre_lister",
                table: "tjenester");
        }
    }
}
