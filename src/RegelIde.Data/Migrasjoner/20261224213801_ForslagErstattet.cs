using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RegelIde.Data.Migrasjoner
{
    /// <summary>[Ny, skjemarunden, docs/41 §5] Statusen «Erstattet» i <c>handling_masterforslag</c>: maskinen har erstattet forslaget med en
    /// direkte kobling (skjemakoblingen er målt over terskelen), eller trukket det fordi regelen ikke lenger gir det. Bare et menneske godkjenner
    /// eller avviser.</summary>
    public partial class ForslagErstattet : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_handling_masterforslag_status",
                table: "handling_masterforslag");

            migrationBuilder.AddCheckConstraint(
                name: "ck_handling_masterforslag_status",
                table: "handling_masterforslag",
                sql: "status IN ('Venter', 'Godkjent', 'Avvist', 'Erstattet')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_handling_masterforslag_status",
                table: "handling_masterforslag");

            migrationBuilder.AddCheckConstraint(
                name: "ck_handling_masterforslag_status",
                table: "handling_masterforslag",
                sql: "status IN ('Venter', 'Godkjent', 'Avvist')");
        }
    }
}
