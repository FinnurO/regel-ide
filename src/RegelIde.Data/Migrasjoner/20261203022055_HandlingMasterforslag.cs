using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RegelIde.Data.Migrasjoner
{
    /// <summary>[Ny, barnehagedemoen PR 3b] Tabellen <c>handling_masterforslag</c>: forslag om at et kommunalt skjema hører til en
    /// mastertjeneste, med regel, grunnlag og status (Venter, Godkjent, Avvist). Se <see cref="HandlingMasterforslagEntitet"/>.</summary>
    public partial class HandlingMasterforslag : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "handling_masterforslag",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    handling_id = table.Column<Guid>(type: "uuid", nullable: false),
                    master_tjeneste_id = table.Column<Guid>(type: "uuid", nullable: false),
                    regel = table.Column<string>(type: "text", nullable: false),
                    grunnlag = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "Venter"),
                    opprettet_av = table.Column<string>(type: "text", nullable: false),
                    opprettet_tidspunkt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    behandlet_av = table.Column<string>(type: "text", nullable: true),
                    behandlet_tidspunkt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("handling_masterforslag_pkey", x => x.Id);
                    table.CheckConstraint("ck_handling_masterforslag_status", "status IN ('Venter', 'Godkjent', 'Avvist')");
                    table.ForeignKey(
                        name: "FK_handling_masterforslag_handlinger_handling_id",
                        column: x => x.handling_id,
                        principalTable: "handlinger",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_handling_masterforslag_tjenester_master_tjeneste_id",
                        column: x => x.master_tjeneste_id,
                        principalTable: "tjenester",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_handling_masterforslag_master",
                table: "handling_masterforslag",
                column: "master_tjeneste_id");

            migrationBuilder.CreateIndex(
                name: "ux_handling_masterforslag",
                table: "handling_masterforslag",
                columns: new[] { "handling_id", "master_tjeneste_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "handling_masterforslag");
        }
    }
}
