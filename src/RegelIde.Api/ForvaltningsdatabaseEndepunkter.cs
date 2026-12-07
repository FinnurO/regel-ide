using RegelIde.Data;

namespace RegelIde.Api;

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-07, forslag B] Oppslag i Forvaltningsdatabasen (Sikt) for modellerere og agenter: søk på navn og én
/// enhet med endringshistorie. Gjennomstrømming med cache i prosessen (<see cref="ForvaltningsdatabaseKlient"/>), ingenting lagres i basen, og
/// ingen oppstartsjobb (CLAUDE.md §4 gjelder ikke). Hvert svar har Sikts faste sitering og forbeholdet om at databasen aldri er hjemmel
/// (CLAUDE.md §24). Svarer databasen ikke, gir endepunktet 502 med meldingen, ikke et tomt svar.
/// </summary>
public static class ForvaltningsdatabaseEndepunkter
{
    public const int MaksNavnelengde = 200;

    public static void MapForvaltningsdatabaseEndepunkter(this WebApplication app)
    {
        var fdb = app.MapGroup("/api/eksterne/forvaltningsdatabasen").WithOpenApi();

        fdb.MapGet("/sok", async (string? navn, ForvaltningsdatabaseKlient klient, CancellationToken ct) =>
            {
                if (string.IsNullOrWhiteSpace(navn) || navn.Trim().Length < 2 || navn.Length > MaksNavnelengde)
                {
                    return Results.BadRequest(new { feil = $"navn må ha 2–{MaksNavnelengde} tegn." });
                }
                try
                {
                    return Results.Ok(await klient.SokAsync(navn, ct));
                }
                catch (FdbUtilgjengeligException ex)
                {
                    return Results.Json(new { feil = ex.Message }, statusCode: StatusCodes.Status502BadGateway);
                }
            })
            .WithName("ForvaltningsdatabasenSok")
            .WithSummary("Søk i Forvaltningsdatabasen (Sikt) på navn eller kortnavn, også tidligere navn (delstreng). Eksakte treff står først. Med Sikts "
                + "sitering og forbeholdet: ekstern kilde, aldri hjemmel (CLAUDE.md §24). Cache i prosessen; ingenting lagres.");

        fdb.MapGet("/enheter/{id:int}", async (int id, ForvaltningsdatabaseKlient klient, CancellationToken ct) =>
            {
                try
                {
                    var svar = await klient.EnhetAsync(id, ct);
                    return svar is null ? Results.NotFound(new { feil = $"Forvaltningsdatabasen har ingen enhet {id}." }) : Results.Ok(svar);
                }
                catch (FdbUtilgjengeligException ex)
                {
                    return Results.Json(new { feil = ex.Message }, statusCode: StatusCodes.Status502BadGateway);
                }
            })
            .WithName("ForvaltningsdatabasenEnhet")
            .WithSummary("Én enhet i Forvaltningsdatabasen med endringshistorien (endringskode, dato, bekreftet dato, navn, relasjoner, dokumentasjon). "
                + "Feltene er databasens og er ikke tolket inn i vår modell; datoene er ikke regnet om. Med sitering og forbehold.");
    }
}
