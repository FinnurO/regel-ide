using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RegelIde.Data.Migrasjoner
{
    /// <inheritdoc />
    public partial class SkjemakoblingHandlingstype : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_skjemakoblinger_lag",
                table: "skjemakoblinger");

            migrationBuilder.DropCheckConstraint(
                name: "ck_skjemakoblinger_mal",
                table: "skjemakoblinger");

            migrationBuilder.DropCheckConstraint(
                name: "ck_skjemakoblinger_utfall",
                table: "skjemakoblinger");

            migrationBuilder.AddCheckConstraint(
                name: "ck_skjemakoblinger_lag",
                table: "skjemakoblinger",
                sql: "lag IN ('aktor', 'hjemmel', 'handlingstype', 'utfort_av')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_skjemakoblinger_mal",
                table: "skjemakoblinger",
                sql: "(utfall = 'aktor' AND virksomhet_id IS NOT NULL) OR (utfall = 'klasse' AND begrep_id IS NOT NULL) OR (utfall = 'hjemmel' AND rettskilde_id IS NOT NULL AND eid IS NOT NULL) OR utfall = 'uten_lovhjemmel' OR utfall IN ('handlingstype', 'ikke_handling', 'utfort_av')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_skjemakoblinger_utfall",
                table: "skjemakoblinger",
                sql: "utfall IN ('aktor', 'klasse', 'hjemmel', 'uten_lovhjemmel', 'handlingstype', 'ikke_handling', 'utfort_av')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_skjemakoblinger_lag",
                table: "skjemakoblinger");

            migrationBuilder.DropCheckConstraint(
                name: "ck_skjemakoblinger_mal",
                table: "skjemakoblinger");

            migrationBuilder.DropCheckConstraint(
                name: "ck_skjemakoblinger_utfall",
                table: "skjemakoblinger");

            migrationBuilder.AddCheckConstraint(
                name: "ck_skjemakoblinger_lag",
                table: "skjemakoblinger",
                sql: "lag IN ('aktor', 'hjemmel')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_skjemakoblinger_mal",
                table: "skjemakoblinger",
                sql: "(utfall = 'aktor' AND virksomhet_id IS NOT NULL) OR (utfall = 'klasse' AND begrep_id IS NOT NULL) OR (utfall = 'hjemmel' AND rettskilde_id IS NOT NULL AND eid IS NOT NULL) OR utfall = 'uten_lovhjemmel'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_skjemakoblinger_utfall",
                table: "skjemakoblinger",
                sql: "utfall IN ('aktor', 'klasse', 'hjemmel', 'uten_lovhjemmel')");
        }
    }
}
