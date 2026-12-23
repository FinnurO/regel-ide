using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RegelIde.Data.Migrasjoner
{
    /// <inheritdoc />
    public partial class Skjemakoblinger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "skjemakoblinger",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    handling_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ekstern_kilde_id = table.Column<Guid>(type: "uuid", nullable: true),
                    kildetype = table.Column<string>(type: "text", nullable: false),
                    lag = table.Column<string>(type: "text", nullable: false),
                    nokkel = table.Column<string>(type: "text", nullable: false),
                    utfall = table.Column<string>(type: "text", nullable: false),
                    art = table.Column<string>(type: "text", nullable: true),
                    virksomhet_id = table.Column<Guid>(type: "uuid", nullable: true),
                    begrep_id = table.Column<Guid>(type: "uuid", nullable: true),
                    rettskilde_id = table.Column<Guid>(type: "uuid", nullable: true),
                    eid = table.Column<string>(type: "text", nullable: true),
                    stotte_kant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    sikkerhet = table.Column<string>(type: "text", nullable: false),
                    grunn = table.Column<string>(type: "text", nullable: true),
                    grunnlag = table.Column<string>(type: "text", nullable: true),
                    konfidens = table.Column<string>(type: "text", nullable: true),
                    regel = table.Column<string>(type: "text", nullable: true),
                    godkjenning = table.Column<string>(type: "text", nullable: false, defaultValue: "maskinelt_foreslatt"),
                    oppdagelses_kilde = table.Column<string>(type: "text", nullable: false),
                    proveniens = table.Column<string>(type: "text", nullable: true),
                    entitetsstatus = table.Column<string>(type: "text", nullable: false, defaultValue: "gjeldende"),
                    opprettet_av = table.Column<string>(type: "text", nullable: false),
                    opprettet_tidspunkt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    sist_endret_tidspunkt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("skjemakoblinger_pkey", x => x.Id);
                    table.CheckConstraint("ck_skjemakoblinger_entitetsstatus", "entitetsstatus IN ('gjeldende', 'foreldet')");
                    table.CheckConstraint("ck_skjemakoblinger_godkjenning", "godkjenning IN ('maskinelt_foreslatt', 'manuelt_foreslatt', 'faglig_vurdert', 'godkjent', 'avvist')");
                    table.CheckConstraint("ck_skjemakoblinger_lag", "lag IN ('aktor', 'hjemmel')");
                    table.CheckConstraint("ck_skjemakoblinger_mal", "(utfall = 'aktor' AND virksomhet_id IS NOT NULL) OR (utfall = 'klasse' AND begrep_id IS NOT NULL) OR (utfall = 'hjemmel' AND rettskilde_id IS NOT NULL AND eid IS NOT NULL) OR utfall = 'uten_lovhjemmel'");
                    table.CheckConstraint("ck_skjemakoblinger_sikkerhet", "sikkerhet IN ('sikker', 'usikker')");
                    table.CheckConstraint("ck_skjemakoblinger_utfall", "utfall IN ('aktor', 'klasse', 'hjemmel', 'uten_lovhjemmel')");
                    table.ForeignKey(
                        name: "FK_skjemakoblinger_begreper_begrep_id",
                        column: x => x.begrep_id,
                        principalTable: "begreper",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_skjemakoblinger_eksterne_kilder_ekstern_kilde_id",
                        column: x => x.ekstern_kilde_id,
                        principalTable: "eksterne_kilder",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_skjemakoblinger_handlinger_handling_id",
                        column: x => x.handling_id,
                        principalTable: "handlinger",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_skjemakoblinger_rettskilder_rettskilde_id",
                        column: x => x.rettskilde_id,
                        principalTable: "rettskilder",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_skjemakoblinger_strukturkanter_stotte_kant_id",
                        column: x => x.stotte_kant_id,
                        principalTable: "strukturkanter",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_skjemakoblinger_virksomheter_virksomhet_id",
                        column: x => x.virksomhet_id,
                        principalTable: "virksomheter",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_skjemakoblinger_begrep_id",
                table: "skjemakoblinger",
                column: "begrep_id");

            migrationBuilder.CreateIndex(
                name: "ix_skjemakoblinger_ekstern_kilde",
                table: "skjemakoblinger",
                column: "ekstern_kilde_id");

            migrationBuilder.CreateIndex(
                name: "ix_skjemakoblinger_kildetype",
                table: "skjemakoblinger",
                column: "kildetype");

            migrationBuilder.CreateIndex(
                name: "ix_skjemakoblinger_rettskilde",
                table: "skjemakoblinger",
                column: "rettskilde_id");

            migrationBuilder.CreateIndex(
                name: "IX_skjemakoblinger_stotte_kant_id",
                table: "skjemakoblinger",
                column: "stotte_kant_id");

            migrationBuilder.CreateIndex(
                name: "ix_skjemakoblinger_virksomhet",
                table: "skjemakoblinger",
                column: "virksomhet_id");

            migrationBuilder.CreateIndex(
                name: "ux_skjemakoblinger",
                table: "skjemakoblinger",
                columns: new[] { "handling_id", "lag", "nokkel" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "skjemakoblinger");
        }
    }
}
