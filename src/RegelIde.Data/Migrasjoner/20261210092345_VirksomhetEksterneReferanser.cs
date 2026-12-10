using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RegelIde.Data.Migrasjoner
{
    /// <inheritdoc />
    public partial class VirksomhetEksterneReferanser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "virksomhet_eksterne_referanser",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    virksomhet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kilde = table.Column<string>(type: "text", nullable: false),
                    ekstern_id = table.Column<string>(type: "text", nullable: false),
                    eksternt_navn = table.Column<string>(type: "text", nullable: false),
                    lenke = table.Column<string>(type: "text", nullable: false),
                    koblingsregel = table.Column<string>(type: "text", nullable: false),
                    sitering = table.Column<string>(type: "text", nullable: false),
                    godkjenning = table.Column<string>(type: "text", nullable: false),
                    oppdagelses_kilde = table.Column<string>(type: "text", nullable: true),
                    opprettet_av = table.Column<string>(type: "text", nullable: false),
                    opprettet_tidspunkt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("virksomhet_eksterne_referanser_pkey", x => x.id);
                    table.CheckConstraint("ck_virksomhet_eksterne_referanser_godkjenning", "godkjenning IN ('maskinelt_foreslatt', 'manuelt_foreslatt', 'faglig_vurdert', 'godkjent', 'avvist')");
                    table.CheckConstraint("ck_virksomhet_eksterne_referanser_kilde", "kilde IN ('forvaltningsdatabasen')");
                    table.CheckConstraint("ck_virksomhet_eksterne_referanser_koblingsregel", "koblingsregel IN ('orgnr', 'navn', 'ny')");
                    table.ForeignKey(
                        name: "FK_virksomhet_eksterne_referanser_virksomheter_virksomhet_id",
                        column: x => x.virksomhet_id,
                        principalTable: "virksomheter",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_virksomhet_eksterne_referanser_virksomhet",
                table: "virksomhet_eksterne_referanser",
                column: "virksomhet_id");

            migrationBuilder.CreateIndex(
                name: "ux_virksomhet_eksterne_referanser_kilde_id",
                table: "virksomhet_eksterne_referanser",
                columns: new[] { "kilde", "ekstern_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "virksomhet_eksterne_referanser");
        }
    }
}
