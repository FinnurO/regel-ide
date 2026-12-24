using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RegelIde.Data.Migrasjoner
{
    /// <inheritdoc />
    public partial class HandlingKildereferanser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "handling_kildereferanser",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    handling_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ekstern_kilde_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kildetype = table.Column<string>(type: "text", nullable: false),
                    ekstern_id = table.Column<string>(type: "text", nullable: false),
                    rolle = table.Column<string>(type: "text", nullable: false),
                    metoder = table.Column<string>(type: "text", nullable: false),
                    sikkerhet = table.Column<string>(type: "text", nullable: false),
                    flertydig = table.Column<bool>(type: "boolean", nullable: false),
                    grunnlag = table.Column<string>(type: "text", nullable: true),
                    oppdagelses_kilde = table.Column<string>(type: "text", nullable: false),
                    opprettet_av = table.Column<string>(type: "text", nullable: false),
                    opprettet_tidspunkt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("handling_kildereferanser_pkey", x => x.Id);
                    table.CheckConstraint("ck_handling_kildereferanser_sikkerhet", "sikkerhet IN ('hoy', 'middels')");
                    table.ForeignKey(
                        name: "FK_handling_kildereferanser_eksterne_kilder_ekstern_kilde_id",
                        column: x => x.ekstern_kilde_id,
                        principalTable: "eksterne_kilder",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_handling_kildereferanser_handlinger_handling_id",
                        column: x => x.handling_id,
                        principalTable: "handlinger",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_handling_kildereferanser_ekstern_kilde",
                table: "handling_kildereferanser",
                column: "ekstern_kilde_id");

            migrationBuilder.CreateIndex(
                name: "ux_handling_kildereferanser",
                table: "handling_kildereferanser",
                columns: new[] { "handling_id", "ekstern_kilde_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "handling_kildereferanser");
        }
    }
}
