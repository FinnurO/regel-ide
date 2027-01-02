using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using RegelIde.Api;
using RegelIde.Api.Autentisering;
using RegelIde.Data;
using RegelIde.Kildekonvertering;

var builder = WebApplication.CreateBuilder(args);

// Miljøspesifikke verdier — hvilke Altinn-brukere som er DAGL, hvilken syntetisk organisasjon
// vi kjører mot — hører ikke hjemme i git. De er flyktige og betyr ingenting i et annet miljø.
// Lokalt legges de i appsettings.Local.json (gitignorert, se appsettings.Local.example.json);
// i drift settes de som miljøvariabler. Se docs/autentisering.md.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

// Filen legges sist i kjeden og ville ellers overstyrt både miljøvariabler og kommandolinje.
// Vi legger dem inn på nytt, slik at den vanlige rekkefølgen står: fil < miljø < kommandolinje.
builder.Configuration.AddEnvironmentVariables();
builder.Configuration.AddCommandLine(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Postgres som standard; SQLite kun når RegelIde:Database sier det (deploy-profilen, se
// docker/README.md). Se Databaseoppsett.cs for hva som faktisk skiller de to.
builder.Services.LeggTilRegelIdeDatabase(builder.Configuration);

// Testbruker-header som standard; Altinn-cookie kun når RegelIde:Autentisering sier det.
// Se Autentiseringsoppsett.cs og docs/autentisering.md.
builder.Services.LeggTilRegelIdeAutentisering(builder.Configuration);
builder.Services.AddScoped<VirksomhetOppslagTjeneste>();
builder.Services.AddScoped<RettskildeRepository>();
builder.Services.AddScoped<VeiledningRepository>();
builder.Services.AddScoped<RettskildeImportTjeneste>();
builder.Services.AddScoped<TekstTaggTjeneste>();
builder.Services.AddScoped<TaggingAlleLagTjeneste>();
builder.Services.AddScoped<TaggOppslagTjeneste>();
builder.Services.AddScoped<TaggEierskapTjeneste>();
builder.Services.AddScoped<HandbokForfatterTjeneste>();
builder.Services.AddScoped<TjenesteregisterTjeneste>();
builder.Services.AddScoped<BegrepsregisterTjeneste>();
builder.Services.AddScoped<BegrepBruktIRettskilderTjeneste>();
builder.Services.AddScoped<BegrepsregisterLeseTjeneste>();
builder.Services.AddScoped<BrukerregisterTjeneste>();
builder.Services.AddScoped<KodelisteregisterTjeneste>();
builder.Services.AddScoped<VirksomhetsbegrepTjeneste>();
// [Ny, registernavn-runden, 2026-09-08] Løser visningsnavnet (navneform med grunn 'gjeldende', ellers
// Virksomhet.Navn) — se klassekommentaren for hvorfor de to formene er forskjellige.
builder.Services.AddScoped<VirksomhetVisningsnavnTjeneste>();
// [ENDRET, issue #311] MyndighetstildelingTjeneste og GruppeMedlemskapTjeneste (og
// VirksomhetRelasjonregisterTjeneste under) er erstattet av ÉN skrivevei for alle strukturkanter.
builder.Services.AddScoped<StrukturkantTjeneste>();
// [Ny, issue #313] Forslagslasteren (konvertering → forslag) og KI-konverteringen den kan kjøre (#308).
builder.Services.AddScoped<RegelIde.Data.Strukturkonvertering.StrukturforslagTjeneste>();
builder.Services.AddScoped<GeneriskNavneformTjeneste>(); // [Ny, issue #378] generiske navneformer og bindingen per rettskilde
builder.Services.AddScoped<GeneriskStandardregelTjeneste>(); // [Ny, issue #394] standardreglene for generiske navneformer
builder.Services.AddScoped<GeneriskForslagTjeneste>(); // [Ny, issue #394 AK 4] veiviserens forslag for generisk omtale
builder.Services.AddScoped<DepartementNavneformHjemmelTjeneste>(); // [Ny, issue #394 AK 9] navneformenes hjemmel i navnevedtaket
// [Ny, issue #385] Aktøridentitet: forslag til gjeldende navneform og aktørtype, navnetreff → kilde og tagg. Skriver bare via endepunkt
// (ingen oppstartsjobb, CLAUDE.md §4).
builder.Services.AddScoped<AktoridentitetTjeneste>();
// [Ny, KI-aktørsveipet 2026-12-07] Sveipet over hele korpuset (POST /api/ki-sporet/aktorsveip). Ingen oppstartsjobb: kjøres bare på kall.
builder.Services.AddScoped<KiAktorsveipTjeneste>();
// [Ny, prosjekteierens avgjørelse 2026-12-07] Rettingene etter verifiseringen mot Forvaltningsdatabasen (POST /api/ki-sporet/fdb-rettinger).
// Ingen oppstartsjobb og ingen nettverkskall: kjøres bare på kall, tørrkjøring er standard.
builder.Services.AddScoped<ForvaltningsdatabaseRettinger>();
builder.Services.AddScoped<KiPrioriteringTjeneste>();
builder.Services.AddScoped<StatsforvalterKlasseTjeneste>();
builder.Services.AddScoped<OpphevetKildeTjeneste>();
// [Ny, prosjekteierens avgjørelse 2026-12-08] KI-sveipene på de prioriterte lovene (POST /api/ki-sporet/prioriterte-lover). Ingen oppstartsjobb:
// kjøres bare på kall, tørrkjøring er standard, og KI kalles bare med ?kiKall=true.
builder.Services.AddScoped<KiSveipPrioriterteTjeneste>();
// [Ny, prosjekteierens avgjørelse 2026-12-08] Aktive statlige virksomheter fra Forvaltningsdatabasen (POST /api/ki-sporet/fdb-statlige).
// Ingen oppstartsjobb: kjøres bare på kall, tørrkjøring er standard.
builder.Services.AddScoped<ForvaltningsdatabaseStatligeTjeneste>();
// [Ny, prosjekteierens avgjørelse 2026-12-10] Enheter i gruppe som klasse med medlemmer, og etat og hovedkontor som to aktører med ledes_av
// (POST /api/ki-sporet/fdb-grupper og /api/ki-sporet/fdb-etat-hovedkontor). Ingen oppstartsjobb: kjøres bare på kall, tørrkjøring er standard.
builder.Services.AddScoped<ForvaltningsdatabaseGrupperTjeneste>();
builder.Services.AddScoped<ForvaltningsdatabaseEtatHovedkontorTjeneste>();
// [Ny, prosjekteierens avgjørelse 2026-12-10] Navneformene som juristrunden på fdb-statlige rettet (POST /api/ki-sporet/fdb-juristrettinger).
builder.Services.AddScoped<ForvaltningsdatabaseJuristrettinger>();
KiAktorsveipTjeneste.Cachefil = builder.Configuration["RegelIde:KiAktorsveip:Cachefil"];
builder.Services.AddScoped<OmgjoringTjeneste>(); // [Ny, issue #386]
builder.Services.AddScoped<KlassemedlemskapTjeneste>(); // [Ny, issue #384] utledet medlemskap («kommune» fra områderegisteret)
builder.Services.AddScoped<KlasseoppsettTjeneste>(); // [Ny, issue #442] klassene fylkeskommune og departement som forslag (skrives bare på kall)
builder.Services.AddScoped<RegjeringenTjeneste>(); // [Ny, issue #486] Statsrådet og tagg per forekomst av «regjeringen», som forslag (skrives bare på kall)
builder.Services.AddScoped<StatsradTjeneste>(); // [Ny, Refs #486 PR 2] Tagg per forekomst av «statsråd», som forslag (skrives bare på kall)
builder.Services.AddScoped<NorgeStatenTjeneste>(); // [Ny, issue #463] Norge (rike), staten og departementene som organer for staten, som forslag (skrives bare på kall)
builder.Services.AddScoped<RegelIde.Data.Strukturkonvertering.KiStrukturkonverterer>();
// [Ny, issue #312 «områderegister»] «Gitt kommune X → fylke, tingrett, lagdømme, statsforvalter, RHF» (AC5).
builder.Services.AddScoped<OmradeOppslagTjeneste>();
builder.Services.AddScoped<KjedeTjeneste>();
builder.Services.AddScoped<TjenestefasitImport>(); // [Ny, barnehagedemoen PR 3]
builder.Services.AddScoped<ApenTjenestekatalogTjeneste>(); // [Ny, pilot sykt barn, 2026-12-11]
builder.Services.AddScoped<HelseforetakKlasserTjeneste>(); // [Ny, pilot sykt barn, 2026-12-11]
builder.Services.AddScoped<KantfilImportTjeneste>(); // [Ny, sameloven kap. 3, 2026-12-23]
builder.Services.AddScoped<SkjemakoblingTjeneste>(); // [Ny, barnehagedemoen PR 3b]
builder.Services.AddScoped<SkjemaAktorHjemmelTjeneste>(); // [Ny, oppdraget 2026-12-23, docs/40]
builder.Services.AddScoped<KommuneskjemaDomeneretting>(); // [Ny, kilde 5, docs/40 §8: Herøy-skjemaene]
builder.Services.AddScoped<KommunemasterTjeneste>(); // [Ny, kommunale mastertjenester 2026-12-24, docs/41]
builder.Services.AddScoped<GruppemasterTjeneste>(); // [Ny, byggesaken 2026-12-25, docs/42] fylkeskommunene og statsforvalterne
builder.Services.AddScoped<KommunaltReglementImport>(); // [Ny, barnehagedemoen PR 6]
builder.Services.AddScoped<StatligDokumentImport>(); // [Ny, korpushull-runden 2026-12-25, docs/42 §9]
builder.Services.AddScoped<KommunaltOrganImport>(); // [Ny, barnehagedemoen PR 6] // [Ny, barnehagedemoen PR 2] kjeden rettskilde → virksomhet → tjeneste
builder.Services.AddScoped<OmradeTilhorighetTjeneste>(); // [Ny, issue #390] «Område og tilhørighet» sett fra aktøren
builder.Services.AddScoped<KompetanseViaKlasseTjeneste>(); // [Ny, issue #418] kompetanse via klasse og rolle, avledet
builder.Services.AddScoped<RegisterkantKunnskapsstatusTjeneste>(); // [Ny, issue #390 AK 4] registerkanter → eksternt dokumentert
builder.Services.AddScoped<KommuneKortformTjeneste>(); // [Ny, issue #390 AK 2] kortform per kommune, som forslag
builder.Services.AddScoped<MerknadshjemmelAvvisningTjeneste>(); // [Ny, issue #419] forslag med hjemmel i merknad/veiledning avvises maskinelt
builder.Services.AddScoped<VirksomhetWhereUsedTjeneste>();
builder.Services.AddScoped<VirksomhetKandidatTjeneste>();
builder.Services.AddScoped<VirksomhetKandidatSveipTjeneste>();
builder.Services.AddScoped<NavnekandidatOppdagelseTjeneste>();
// docs/31-navneform-berikelse-snl-ssr-spesifikasjon.md — to nøkkelfrie, ratelimit-udokumenterte
// eksterne API-er (SNL/SSR), samme "AddHttpClient<T>() uten navn/konfig"-mønster som LovdataBulkHenter
// m.fl. lenger ned i denne fila.
builder.Services.AddHttpClient<EksternNavneoppslagTjeneste>();
builder.Services.AddScoped<BegrepsforekomstTjeneste>();
// [Ny, #212, 2026-09-10] Deteksjon/kø/bekreftelse for «definert likt som»-relasjoner mellom begreper.
builder.Services.AddScoped<BegrepDefinisjonRelasjonTjeneste>();
// [Ny, hjemmel-presisjon-runden, 2026-09-10, issue #217] Etterfylling av ledd-presisjon på hjemler
// som ble importert før presisjonen ble lest — parser den ALLEREDE LAGREDE rå-HTML-en, henter
// ingenting fra Lovdata.
builder.Services.AddScoped<HjemmelPresisjonEtterfyllingTjeneste>();
// [Ny, fastsatt-av-runden, 2026-09-10, issue #215] Etterfylling av «Fastsatt av» — reparser feltet
// annet_om_dokumentet, som har vært lagret hele tiden. Henter ingenting eksternt.
builder.Services.AddScoped<FastsattAvEtterfyllingTjeneste>();
// [Ny, hjemmel-validering-runden, 2026-09-10, issue #233] Kontroll av at hjemmelrelasjonene peker på
// bestemmelser som finnes. Ren lesing, ingenting eksternt.
builder.Services.AddScoped<HjemmelValideringTjeneste>();
// [Ny, issue #249, 2026-09-10] Det varige, generiske kildefeil-registeret — se KildefeilEntitet.
builder.Services.AddScoped<KildefeilTjeneste>();
// [Ny, issue #429] Funn til vurdering — se FunnTjeneste og FunnEndepunkter.
builder.Services.AddScoped<FunnTjeneste>();
builder.Services.AddScoped<BarnehagedemoTjeneste>(); // [Ny, barnehagedemoen PR 7] sjekklista på «Til vurdering»
builder.Services.AddScoped<UtgattAktorFunnregel>(); // [Ny, #429 PR 2] maskinregelen for utgåtte aktører, tørrkjøring som standard
// [Ny, #472 PR 1] Hjemmelsstatus per hjemmel. Ingen oppstartsjobb: regelen kjøres bare fra endepunktet, tørrkjøring som standard. Den
// kunngjorte teksten hentes fra Lovtidend-arkivet bare når endepunktet ber om det (?lovtidend, standard true).
builder.Services.AddScoped<IKunngjortTekstkilde, LovtidendKunngjortTekstkilde>();
builder.Services.AddScoped<HjemmelsstatusRegel>();
builder.Services.AddScoped<HjemmelOpphevetFunnregel>(); // [Ny, #472 PR 2] funnregelen «Hjemmel opphevet», tørrkjøring som standard
// [Ny, issue #440] Aktørkøen (bare lesing i PR 1) — se AktorkoTjeneste og AktorkoEndepunkter.
builder.Services.AddScoped<AktorkoTjeneste>();
builder.Services.AddScoped<AktorsideTjeneste>(); // [Ny, issue #441] den samlede aktørsiden (lesing + «Godkjenn hjemmelen»)
builder.Services.AddScoped<AktorkoSkrivTjeneste>(); // [Ny, issue #440 PR 2] skrivingen i aktørkøen, én transaksjon per handling
builder.Services.AddScoped<AktorkoRelasjonTjeneste>(); // [Ny, issue #469] forhåndsklassifiseringens relasjoner som strukturkanter, én knapp per relasjon
builder.Services.AddScoped<TilVurderingTjeneste>(); // [Ny, issue #517] tellingene til startsiden «Til vurdering»; bare lesing
builder.Services.AddScoped<BegrepsoppdagelseSveipTjeneste>();
builder.Services.AddScoped<BegrepHaleparentesRettingTjeneste>(); // [Ny, begrepsregisteret 2026-12-24]
builder.Services.AddScoped<VilkarregisterTjeneste>();
builder.Services.AddScoped<RegelnoderegisterTjeneste>();
builder.Services.AddScoped<UnntaksregisterTjeneste>();
builder.Services.AddScoped<DatasettregisterTjeneste>();
builder.Services.AddScoped<VilkarstreKommentarTjeneste>();
builder.Services.AddScoped<HendelseregisterTjeneste>();
builder.Services.AddScoped<TjenesteavhengighetregisterTjeneste>();
builder.Services.AddScoped<VirksomhetSlettTjeneste>();
builder.Services.AddScoped<HandlingregisterTjeneste>();
builder.Services.AddScoped<HandlingTjenesteregisterTjeneste>();
builder.Services.AddScoped<BrukerVisningsinnstillingTjeneste>();
builder.Services.AddScoped<TjenesteEksportTjeneste>();
builder.Services.AddScoped<RettighetModellEksportTjeneste>();
builder.Services.AddScoped<TjenestereiseGrafTjeneste>();
builder.Services.AddScoped<KunnskapsbibliotekTjeneste>();
// "Stub" (default) eller "OpenAiKompatibel" — se docs/14-byggesteg5-teknisk-design.md. Bytte krever
// restart av API-et; å gjøre dette velgbart fra en admin-side i appen er en senere, avgrenset
// utvidelse (flytt valget til en DB-lagret innstilling + en dispatcher-IKiAgentKlient).
// "OpenAiKompatibel" er ikke bundet til én leverandør — BaseUrl/Modell/ApiKey er alle konfig
// (RegelIde:KiAgent:*), så samme klasse fungerer mot HostYourAI, OpenRouter, eller noe helt annet.
if (builder.Configuration["RegelIde:KiAgent:Leverandor"] == "OpenAiKompatibel")
{
    builder.Services.AddHttpClient<IKiAgentKlient, KiAgentKlientOpenAiKompatibel>();
}
else
{
    builder.Services.AddScoped<IKiAgentKlient, KiAgentKlientStub>();
}
builder.Services.AddScoped<BegrepsforslagTjeneste>();
// [Ny, issue #285] KI-drevet TILLEGG til det deterministiske navnekandidat-sveipet — samme
// Stub/OpenAiKompatibel-KI-klient som over, ingen egen leverandørvalg-konfig. Se
// VirksomhetOgGruppeKiOppdagelseTjeneste for hvorfor den kaller de andre tjenestene direkte i stedet
// for et eget HTTP-kall (samme kodesti som de eksisterende endepunktene).
builder.Services.AddScoped<VirksomhetOgGruppeKiOppdagelseTjeneste>();
// Byggesteg 5 runde 4 (RAG-spike) — samme "Stub eller OpenAiKompatibel"-mønster som IKiAgentKlient
// over, men egen konfig (RegelIde:KiAgent:EmbeddingBaseUrl/EmbeddingModell) siden en leverandør
// typisk har separate URL-er/modellnavn for chat-completions og embeddings. Om HostYourAI faktisk
// tilbyr embeddings er ubekreftet (se docs/13-backlog.md) — Stub-fallback lar API-et starte og
// TjenesteforslagTjeneste.KjorForslagMedRagAsync kjøre uten en ekte leverandør konfigurert.
if (builder.Configuration["RegelIde:KiAgent:EmbeddingBaseUrl"] is not null)
{
    builder.Services.AddHttpClient<IEmbeddingKlient, EmbeddingKlientOpenAiKompatibel>();
}
else
{
    builder.Services.AddScoped<IEmbeddingKlient, EmbeddingKlientStub>();
}
builder.Services.AddScoped<RettskildeEmbeddingTjeneste>();
builder.Services.AddScoped<TjenesteforslagTjeneste>();
// «Foreslå handlinger» (handlingsforslag-ki-omfang-runden) — omfang "handling" for EN eksisterende
// tjeneste. Samme IKiAgentKlient som over (Stub/OpenAiKompatibel), ingen egen leverandørvalg-konfig.
builder.Services.AddScoped<HandlingsforslagTjeneste>();
// [Ny, issue #286] Regelverksreferanseforslag for EKSISTERENDE tjenester uten koblinger — samme
// IKiAgentKlient/IEmbeddingKlient-oppsett som over.
builder.Services.AddScoped<TjenesteRegelverksreferanseforslagTjeneste>();
// [Ny, issue #290] Samme mønster, for Handling-regelverksreferanser (Oppgaveregister-importen) — se
// HandlingRegelverksreferanseforslagTjeneste sin klassekommentar for hvorfor den IKKE trenger
// IEmbeddingKlient (deterministisk regex+bekreftelse-innsnevring, ikke embedding-basert).
builder.Services.AddScoped<HandlingRegelverksreferanseforslagTjeneste>();
// [ENDRET, 2027-01-01] RegelIde:Lovdata:LokalArkivmappe (valgfri) leser arkivet fra en mappe i stedet for å laste det ned, se LovdataBulkHenter.
builder.Services.AddHttpClient(nameof(LovdataBulkHenter)).AddTypedClient((http, sp) =>
    new LovdataBulkHenter(http, sp.GetRequiredService<IConfiguration>()["RegelIde:Lovdata:LokalArkivmappe"]));
builder.Services.AddScoped<LovdataKatalogTjeneste>();
builder.Services.AddScoped<LovdataFullimportTjeneste>();
builder.Services.AddScoped<DisposisjonstypeTjeneste>(); // [Ny, issue #395]
builder.Services.AddScoped<VedtaksformTjeneste>(); // [Ny, issue #446 PR 1]
builder.Services.AddScoped<LovtidendImportTjeneste>(); // [Ny, issue #395]
builder.Services.AddScoped<RettskildeKonverterPaaNyttTjeneste>(); // [Ny, issue #397]
builder.Services.AddScoped<DepartementLivslopTjeneste>(); // [Ny, issue #395]
builder.Services.AddScoped<LovdataImportstatusTjeneste>();
// Full Lovdata-synkronisering ved oppstart (docs/13-backlog.md §6) — se klassekommentaren for
// hvorfor dette er en BackgroundService og ikke et synkront steg i oppstartsblokken under.
builder.Services.AddHostedService<LovdataFullimportBakgrunnstjeneste>();
// Administrasjon-Lovdata-resynk (GitHub-issue #104): manuell trigger + database-lagret frekvens +
// kjøre-historikk. TimeProvider.System registrert her (i stedet for i RegelIde.Data, som er ASP.NET-fri)
// slik at BÅDE LovdataResynkPlanleggerTjeneste (Data, scoped) og LovdataResynkPlanleggerBakgrunnstjeneste
// (Api, singleton BackgroundService) kan injisere en ekte klokke — testene erstatter denne med en enkel
// fake i stedet for å vente på ekte Task.Delay, se LovdataResynkPlanleggerTjenesteTests.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<LovdataResynkKjoringTjeneste>();
builder.Services.AddScoped<LovdataResynkInnstillingTjeneste>();
builder.Services.AddScoped<LovdataResynkPlanleggerTjeneste>();
builder.Services.AddHostedService<LovdataResynkPlanleggerBakgrunnstjeneste>();
builder.Services.AddHttpClient<OppgaveregisterHenter>();
builder.Services.AddHttpClient<BrregKlient>();
// [Ny, prosjekteierens avgjørelse 2026-12-07] Oppslag i Forvaltningsdatabasen (Sikt), åpne endepunkter, cache i prosessen, ingen lagring.
builder.Services.AddHttpClient<ForvaltningsdatabaseKlient>();
// [Ny, registernavn-runden, 2026-09-08] Setter Virksomhet.Navn til Brregs egen form for alle rader i
// katalogfila, og oppretter navneformene visningen bruker (SSR for kommuner, SNL/godkjent liste for
// resten). BackgroundService og ikke et steg i oppstartsblokken: første kjøring gjør inntil 447
// Brreg-kall pluss inntil 402 SSR/SNL-kall — samme begrunnelse som LovdataFullimportBakgrunnstjeneste.
builder.Services.AddScoped<VirksomhetRegisternavnSynkTjeneste>();
builder.Services.AddHostedService<VirksomhetRegisternavnSynkBakgrunnstjeneste>();
builder.Services.AddHttpClient<AltinnRessursHenter>();
// info.altinn.no returnerer 403 uten en nettleserlignende User-Agent (bekreftet ved live-verifisering
// av testfixturene i src/RegelIde.Data.Tests/Testdata/AltinnHosting/, samme header Johanns
// referanseskript setter) — data.brreg.no/tjenesteoversikten.no over krever ingen tilsvarende header.
builder.Services.AddHttpClient<AltinnSkjemaoversiktHenter>(c =>
    // EKTE FUNN 2026-08-14 (ved live-verifisering, ikke fanget av testsuiten siden den stubber
    // HttpMessageHandler og dermed hopper over ekte header-validering): "høster" inneholder "ø", en
    // ikke-ASCII-karakter. HttpClient krever ASCII-only header-verdier og kaster
    // HttpRequestException på HELT FØRSTE kall — hele høstingen feilet 100 % av tiden. "hoster" (uten
    // ø) løser det uten å endre meningen.
    c.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; RegelIde-hoster/1.0; +https://github.com/FinnurO/regel-ide)"));
// Fil-basert, ikke URL-basert (se TjenestelisteImporter.cs klassekommentar) — ingen HttpClient å registrere.
// Delt av begge fil-baserte kildene (Statsforvalter-tjenester + fylkeskommune-dialogtjenester).
builder.Services.AddScoped<TjenestelisteImporter>();
// Sjette kilde i høstelaget — også fil-basert, men strukturelt ulik (nestet-per-kommune, ikke et bart
// tjeneste-array) nok til å ha fått sin egen klasse i stedet for en tredje TjenestelisteImporter-kildetype,
// se KommuneTjenesteHenter.cs klassekommentar.
builder.Services.AddScoped<KommuneTjenesteHenter>();

const string VitePolicy = "ViteDevServer";
builder.Services.AddCors(o => o.AddPolicy(VitePolicy, p => p
    // [ENDRET, issue #395] + 5373: byggeagentenes web-port ved kaldsjekk i en worktree (5187/5173 er hovedappen på master).
    .WithOrigins("http://localhost:5173", "http://127.0.0.1:5173", "http://localhost:5373", "http://127.0.0.1:5373")
    .AllowAnyMethod()
    .AllowAnyHeader()));

var app = builder.Build();

// Altinns app-cluster serverer appen under /{org}/{app}/, og ingressen stripper IKKE prefikset —
// appen forventes å håndtere det selv. UsePathBase fjerner det fra stien før ruting, slik at
// resten av pipelinen kan fortsette å tenke i «/api/...» og «/helse». Må ligge først; en
// middleware registrert før denne ser fortsatt hele stien.
// Tom verdi ⇒ ingen effekt, så lokal kjøring er uendret. Se docs/deploy-altinn-app-cluster.md.
var stiprefiks = Stiprefiks.Les(app.Configuration);
if (stiprefiks is not null)
{
    app.UsePathBase(stiprefiks);

    // Det eksplisitte UseRouting-kallet er nødvendig, ikke pynt. WebApplication setter inn sitt
    // eget UseRouting FØRST i pipelinen når man ikke kaller det selv — da har rutingen allerede
    // matchet på full sti, og UsePathBase over kommer for sent. Symptomet er lumsk: endepunktene
    // svarer fortsatt på rot, mens alt under prefikset faller til SPA-fallbacken og gir 200 med
    // text/html. Kaller vi UseRouting her, brukes denne posisjonen i stedet.
    app.UseRouting();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(VitePolicy);

// I containeren (docker/Dockerfile) serveres API og SPA fra samme origin over ren HTTP —
// TLS termineres av ingress foran oss. UseHttpsRedirection ville da bare logge en advarsel
// om at den ikke finner noen HTTPS-port. Utenfor container er oppførselen som før.
var bakEnTerminerendeProxy = app.Configuration.GetValue("RegelIde:BakEnTerminerendeProxy", false);
if (!bakEnTerminerendeProxy)
{
    app.UseHttpsRedirection();
}

// Serverer den ferdigbygde SPA-en hvis den er lagt inn ved siden av API-et (wwwroot).
// Tom mappe utenfor container ⇒ ingen effekt, og `vite dev` brukes som før.
//
// Merk at UseDefaultFiles er bevisst IKKE med: den ville sendt «/» til index.html på disk, som
// serveres rått av UseStaticFiles og dermed uten omskrevet <base href>. Forsiden ville altså
// fungert lokalt og vært knekt under et sti-prefiks. «/» håndteres i stedet av MapFallback nederst.
app.UseStaticFiles();

// No-op under testbruker-profilen (ingen skjemaer registrert), så rekkefølgen er den samme uansett.
var autentiseringsprofil = Autentiseringsoppsett.LesProfil(app.Configuration);
if (autentiseringsprofil is Autentiseringsprofil.Altinn)
{
    app.UseAuthentication();
    app.UseAuthorization();

    // Uten denne ber ingenting brukeren om å logge inn: JwtBearer validerer cookien hvis den er
    // der og går videre uten identitet hvis den ikke er der. SPA-en lastet derfor fint for en
    // utlogget bruker og feilet først på første API-kall. Må ligge etter UseAuthentication —
    // ellers er User alltid tom og alt blir redirectet. Se Altinninnlogging.cs.
    app.BrukAltinninnlogging(app.Services.GetRequiredService<Altinninnstillinger>(), bakEnTerminerendeProxy);
}

// Enkel liveness/readiness for klyngen: svarer 200 først når databasen faktisk svarer.
// Altinns app-Helm-chart har hardkodet probe-sti /health, og den er ikke konfigurerbar i
// values.yaml. Uten dette aliaset ville /health truffet SPA-fallbacken under og svart 200
// text/html uansett — probene ville altså rapportert klar også med død database, som er verre
// enn å feile. Begge stiene deler samme handler, så de kan ikke drive fra hverandre.
foreach (var sti in new[] { "/helse", "/health" })
{
    app.MapGet(sti, async (RegelIdeDbContext db, CancellationToken ct) =>
            await db.Database.CanConnectAsync(ct)
                ? Results.Ok(new { status = "oppe" })
                : Results.StatusCode(StatusCodes.Status503ServiceUnavailable))
        .WithName($"Helsesjekk{sti.Replace("/", "_")}")
        .WithSummary("Svarer 200 når API-et er oppe og databasen svarer.")
        .ExcludeFromDescription();
}

// Migrer og førstegangs-sås de kjente fixture-dokumentene hvis basen er tom — kun en utviklings-
// bekvemmelighet ("virker rett ut av boksen"), ikke en generell import-mekanisme. Ekte import skjer
// via egne endepunkter/verktøy når byggesteg 1s importfunksjon (kap. 3.3 i produktkrav) bygges videre.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<RegelIdeDbContext>();
    await Databaseoppsett.SorgForSkjemaAsync(db);

    if (!await db.Rettskilder.AnyAsync())
    {
        // Stien er konfigurerbar fordi containeren ikke har repoets mappestruktur rundt seg
        // (der ligger kildene på /kilder). Fallback er den samme relative stien som før.
        var kildemappe = app.Configuration["RegelIde:Kildemappe"]
            ?? Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "..", "data", "kilder", "raw-lovdata"));
        if (Directory.Exists(kildemappe))
        {
            var importer = scope.ServiceProvider.GetRequiredService<RettskildeImportTjeneste>();
            foreach (var fil in Directory.EnumerateFiles(kildemappe, "*.html").OrderBy(f => f))
            {
                var resultat = LovdataKonverterer.Konverter(File.ReadAllText(fil));
                await importer.ImporterAsync(resultat);
            }
        }
    }

    // Enkel testbruker-seeding (2026-07-24) — IKKE ekte autentisering. Erstattes av Ansattporten-
    // innlogging senere; se Bruker-kommentaren i RegelIde.Data/Entiteter.cs.
    if (!await db.Brukere.AnyAsync())
    {
        // OpprettetTidspunkt settes eksplisitt: på Postgres ville now() dekket det, men den
        // databasestandarden finnes ikke på SQLite-profilen. Dette er eneste stedet i koden som
        // lente seg på den.
        var testkommunen = new Virksomhet
        {
            Id = Guid.NewGuid(), Navn = "Testkommunen", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Virksomheter.Add(testkommunen);
        db.Brukere.AddRange(
            new Bruker { Id = Guid.NewGuid(), Navn = "Kari Jurist", VirksomhetId = testkommunen.Id, Rolle = "Jurist" },
            new Bruker { Id = Guid.NewGuid(), Navn = "Ola Fagansvarlig", VirksomhetId = testkommunen.Id, Rolle = "Fagansvarlig" },
            new Bruker { Id = Guid.NewGuid(), Navn = "Per Saksbehandler", VirksomhetId = testkommunen.Id, Rolle = "Saksbehandler" },
            new Bruker { Id = Guid.NewGuid(), Navn = "Anne Systemforvalter", VirksomhetId = testkommunen.Id, Rolle = "Systemforvalter" });
        await db.SaveChangesAsync();
    }

    // Tag-kind-konfigurasjon (2026-07-25) — global, ikke virksomhets-scopet. Erstatter en tidligere
    // hardkodet liste; se TaggKindKonfigurasjonEntitet-kommentaren i RegelIde.Data/Entiteter.cs.
    //
    // (2026-08-22: en femte "virksomhet"-kind ble kort lagt til her og reverdert samme runde — en
    // løpetekst-omtale av en virksomhet skulle tagges som 'begrep' mot en navneform-rad
    // (Begrepskategori='virksomhet', docs/20 §2.3), IKKE direkte mot Virksomhet-katalogen.)
    //
    // [OMGJORT, navnekandidat-wizard-runden, 2026-09-07] "virksomhet" er nå tilbake, BEVISST: uten
    // en egen kind kan ikke en behandlet navnekandidat vises som et EGET, valgbart lag i
    // rettskildeteksten (lag-velgeren i TagTekst.tsx er nettopp denne tabellen), og bestillingen
    // krever at taggen peker på selve virksomheten. Kjeden tagg → navneform → navneformgrunn er
    // fortsatt gjenfinnbar (taggens QuoteExact ER navneformens Term). Se
    // NavnekandidatOppdagelseTjeneste.KoblTilVirksomhetAsync for den fulle begrunnelsen, og
    // TekstTaggTjeneste.KobleTilEntitetAsync for valideringsgrenen.
    //
    // Seeden er PER KODE idempotent, ikke "hopp over alt hvis tabellen har rader": et eksisterende
    // miljø har allerede de fire opprinnelige radene, så en "!AnyAsync()"-guard rundt HELE blokken
    // (som den var) ville aldri lagt til den femte der — bare i en fersk database. Det var nettopp
    // dette som gjorde en ny kind til en manuell SQL-jobb i drift.
    var onskedeTaggKinds = new[]
    {
        new TaggKindKonfigurasjonEntitet { Id = Guid.NewGuid(), Kode = "begrep", Navn = "Begrep", Farge = "accent", Sorteringsrekkefolge = 0 },
        new TaggKindKonfigurasjonEntitet { Id = Guid.NewGuid(), Kode = "tjeneste", Navn = "Tjeneste", Farge = "info", Sorteringsrekkefolge = 1 },
        new TaggKindKonfigurasjonEntitet { Id = Guid.NewGuid(), Kode = "vilkar", Navn = "Vilkår", Farge = "warning", Sorteringsrekkefolge = 2 },
        new TaggKindKonfigurasjonEntitet { Id = Guid.NewGuid(), Kode = "regel", Navn = "Regel", Farge = "success", Sorteringsrekkefolge = 3 },
        // 'brand1' er verifisert mot installert digdir.css (base-default/surface-tinted/text-default/
        // border-default finnes alle) — de tre siste er nettopp de TagTekst.tsx interpolerer. Ikke gjettet.
        new TaggKindKonfigurasjonEntitet { Id = Guid.NewGuid(), Kode = "virksomhet", Navn = "Virksomhet", Farge = "brand1", Sorteringsrekkefolge = 4 },
    };
    var eksisterendeTaggKindKoder = await db.TaggKindKonfigurasjoner.Select(k => k.Kode).ToListAsync();
    var manglendeTaggKinds = onskedeTaggKinds.Where(k => !eksisterendeTaggKindKoder.Contains(k.Kode)).ToList();
    if (manglendeTaggKinds.Count > 0)
    {
        // Kun MANGLENDE koder legges til. En kode som alt finnes røres ikke — Navn/Farge/
        // Sorteringsrekkefolge kan være endret bevisst i drift, og skal ikke overskrives ved oppstart.
        db.TaggKindKonfigurasjoner.AddRange(manglendeTaggKinds);
        await db.SaveChangesAsync();
    }

    // Relasjonstype-konfigurasjon (docs/29 §Del C, §C.2) — samme verifiserte driftsmønster som
    // tag-kind-konfigurasjonen over: seed-ved-oppstart, ÉN read-only GET-endepunkt, ingen
    // admin-CRUD-UI (det finnes heller ikke for tag-kinds i dag).
    //
    // [ENDRET, etterfølgelse-runden, 2026-09-09] Vakten sjekker nå PER KODE, ikke «er hele tabellen
    // tom». Den gamle formen (`if (!await db.RelasjonsTypeKonfigurasjoner.AnyAsync())`) brøt i det
    // øyeblikket migrasjonen `LeggTilRelasjonstypeOppgaverOverfortTil` la inn sin rad: i en FERSK
    // base kjører migrasjonene FØR denne seeden, tabellen var dermed ikke lenger tom, og de fire
    // opprinnelige typene ble aldri seedet i det hele tatt. Tre API-tester fanget det.
    //
    // Samme feilklasse som CLAUDE.md §4 beskriver for seed-vakter: vakten må sjekke den STABILE
    // NØKKELEN for raden den beskytter, ikke en egenskap ved hele tabellen.
    // [ENDRET, issue #311] Lista er flyttet til Strukturkanter.Startsett (med kategori, og utvidet med
    // docs/33 §4.3-startsettet for alle åtte kategorier) slik at testene seeder nøyaktig samme typer. Vakten
    // er fortsatt per stabil nøkkel — nå (kategori, kode). [Etterfølgelse-typen «oppgaver_overfort_til»
    // (issue #134, advokatloven § 73) og begrunnelsen for den står nå i Startsett.]
    // [ENDRET, issue #330, 2026-10-08] De fem gamle R-kodene (underlagt, sekretariat, klageinstans, enhet_i,
    // oppgaver_overfort_til) er fjernet fra Startsett, så denne seeden legger dem ikke inn igjen etter at
    // migrasjonen HarmoniserRelasjonskoder har konvertert radene og slettet kodene (RelasjonskodeHarmonisering).
    await Strukturkanter.SeedStartsettAsync(db);

    // Testkommunens egne lokale rettskilder (2026-07-29, docs/06-veikart.md) — idempotent, guardet
    // internt per rettskilde (ikke "!AnyAsync" på hele tabellen, siden dette kjører etter at
    // Lov/Forskrift kan være importert fra før). Se TestkommuneInnholdSeed.cs for proveniens.
    await TestkommuneInnholdSeed.SeedAsync(db);

    // Byggesteg 5 runde 3 (docs/14-byggesteg5-teknisk-design.md) — testcase for ekte KI-agentkjøring
    // mot ekte data. Kun Virksomhet+Bruker seedet her; rettskilde/fil/lenke/agent-kjøring gjøres
    // live gjennom appen.
    await AgderFylkeskommuneSeed.SeedAsync(db);

    // Byggesteg 2-testcaseinnhold (2026-07-29, docs/06-veikart.md) — tjeneste/begreper/kodelister for
    // "Alminnelig skjenkebevilling". Kjøres etter alkoholloven-importen over (no-op hvis den mangler).
    await Byggesteg2InnholdSeed.SeedAsync(db);

    // Byggesteg 4 runde 1-testcaseinnhold (2026-07-30) — vilkårstreet fra docs/01-referansemodell.md
    // §5.5. Kjøres etter byggesteg 2 (no-op hvis tjenesten/begrepet den trenger ikke finnes ennå).
    await Byggesteg4VilkarstreSeed.SeedAsync(db);
    await KommunaleParametreSeed.SeedAsync(db);

    // Fasit-runde 4-innhold (2026-07-31, docs/12-fasit-handbok-leveranse.md) — det som opprinnelig ble
    // bygget via ekte, live API-kall mot en kjørende instans, nå som gjentakbar seed slik at
    // RundskrivReproduksjonTests.cs faktisk måler det samme innholdet i test-databasen. Kjøres etter
    // Byggesteg4VilkarstreSeed (krever rotnoden + Vandelsvilkåret den bygger).
    await FasitRunde4Seed.SeedAsync(db);

    // Hendelse + Tjenesteavhengighet (2026-07-31, docs/03-domenemodell.md §1.5, docs/13-backlog.md §2.1)
    // — kobler de 13 fasit-tjenestene faktisk sammen med "Alminnelig skjenkebevilling" i stedet for at
    // de forblir frittstående. Kjøres etter FasitRunde4Seed (krever tjenestene den oppretter).
    await HendelseTjenesteavhengighetSeed.SeedAsync(db);

    // Bergen kommunes nettside-/håndbok-dokumentgraf-korpus (2026-08-13, docs/15-handbok-dokumentgraf-
    // notat.md, byggesteg-1-utvidelsen — applikasjonslaget). Egen mor-mappe (ikke den samme
    // "raw-lovdata"-spesifikke `kildemappe`-variabelen over) siden BergenKorpusSeed selv trenger
    // BÅDE raw-lovdata, raw-handbok OG raw-nettside — samme konfigurerbare-sti-begrunnelse.
    var dataKilderRotmappe = app.Configuration["RegelIde:DataKilderRotmappe"]
        ?? Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "..", "data", "kilder"));
    await BergenKorpusSeed.SeedAsync(db, dataKilderRotmappe);

    // Rettighet/Handling-modellrunden (2026-08-20) — overfører den hånd-skrevne modellutforskningen
    // (serveringsbevilling-modell-forslag.json) til ekte rader. Kjøres etter FasitRunde4Seed (krever
    // Serveringsbevilling) og BergenKorpusSeed (krever Bergen kommune-virksomheten, som Fettutskiller
    // opprettes under).
    await ServeringsbevillingModellSeed.SeedAsync(db);

    // Organisasjonsregister (2026-08-14) — norske kommuner/fylkeskommuner fra Johanns eksport, se
    // OrganisasjonsregisterSeed.cs. Kjøres SIST av virksomhet-seedene over, slik at matching mot
    // Testkommunen/Agder/Bærum+Tønsberg/Bergen faktisk finner de eksisterende radene i stedet for å
    // opprette duplikater.
    await OrganisasjonsregisterSeed.SeedAsync(db);

    // Departement-virksomhet-lenke (2026-08-30, docs/ tilsvarende plan) — de resterende 13 av 17 norske
    // departementer (4 fantes allerede via OrganisasjonsregisterSeed over). Kjøres ETTER den, slik at
    // matching på Organisasjonsnummer faktisk finner de 4 eksisterende radene i stedet for å duplisere.
    await DepartementSeed.SeedAsync(db);

    // Engangs-tilbakefylling av RettskildeEntitet.AnsvarligDepartement (2026-08-30) — feltet fylles
    // kun ut ved IMPORT (RettskildeImportTjeneste), så alle rettskilder importert FØR kolonnen fantes
    // (bekreftet: alle ~5900 eksisterende) har den NULL selv om verdien hele tiden har ligget lagret i
    // AknXml. Idempotent (se AnsvarligDepartementBackfillTjeneste.cs) — trygt å kjøre på hver oppstart,
    // rører aldri rader som allerede har verdien satt. Kjøres ETTER DepartementSeed over (ren
    // kolonne-tilbakefylling, avhenger ikke av Virksomhet-katalogen, men logisk hører den sammen med
    // resten av departement-arbeidet fra samme dato).
    var ansvarligDepartementAntall = await AnsvarligDepartementBackfillTjeneste.KjorAsync(db);
    app.Logger.LogInformation(
        "AnsvarligDepartement-tilbakefylling fullført: {Antall} rettskilder oppdatert fra allerede lagret AknXml.",
        ansvarligDepartementAntall);

    // [FJERNET — registernavn-runden, 2026-09-08] Her sto VirksomhetNavnKasusBackfillTjeneste, som
    // hevet forbokstaven i hvert " / "-skilte navneledd. Den er slettet: navnet er nå registerets egen
    // form (#158), og den lesbare formen bæres av navneformer hentet fra Kartverkets SSR / SNL / en
    // godkjent liste. Se VirksomhetRegisternavnSynkBakgrunnstjeneste, som er registrert som
    // BackgroundService lenger opp — den kan ikke stå her, siden den gjør hundrevis av eksterne kall.

    // [Ny, navneform-kjede-runden, 2026-09-08] Flytter eksisterende 'virksomhet'-taggers RefId fra
    // Virksomhet-raden til NAVNEFORM-raden — se TekstTaggEntitet.RefId og tjenestens klassekommentar.
    //
    // MÅ kjøres FØR SamiskSprakforvaltningSeed under, ikke etter: seeden gjenkjenner en eksisterende
    // tagg på (Kind, RefId), og med RefId nå = navneformens id ser den IKKE en gammel rad som peker på
    // virksomheten — den ville opprettet en dublett ved siden av hver gamle (observert: 14 dubletter).
    // Migreres FØRST, finner seeden radene som allerede riktige og gjør ingenting. Tjenestens
    // klassekommentar dokumenterer dette eksplisitt. Idempotent — trygt på hver oppstart.
    var taggMigrering = await VirksomhetTaggNavneformBackfillTjeneste.KjorAsync(db);
    app.Logger.LogInformation(
        "Navneform-kjede-migrering: {Flyttet} 'virksomhet'-tagger flyttet fra virksomhet til navneform, "
        + "{Allerede} pekte allerede riktig, {Arkiverte} foreldede dubletter arkivert, "
        + "{Uflyttbare} kunne ikke flyttes.",
        taggMigrering.Flyttet.Count, taggMigrering.AlleredeFlyttet,
        taggMigrering.ArkiverteDubletter.Count, taggMigrering.Uflyttbare.Count);
    foreach (var arkivert in taggMigrering.ArkiverteDubletter)
    {
        app.Logger.LogInformation(
            "Navneform-kjede-migrering arkiverte foreldet dublett-tagg {TaggId} («{QuoteExact}») — "
            + "posisjonen er allerede tagget mot navneform {NavneformId}.",
            arkivert.TaggId, arkivert.QuoteExact, arkivert.NavneformId);
    }
    foreach (var uflyttbar in taggMigrering.Uflyttbare)
    {
        // LogWarning, ikke Information: en urørt rad er en tagg UI-et ikke klarer å resolve, og skal
        // være synlig — ikke stilltiende akseptert. Samme holdning som samiskSeed.HoppetOver.
        app.Logger.LogWarning(
            "Navneform-kjede-migrering kunne ikke flytte tagg {TaggId} («{QuoteExact}», RefId {RefId}): {Grunn}",
            uflyttbar.TaggId, uflyttbar.QuoteExact, uflyttbar.RefId, uflyttbar.Grunn);
    }

    // [Ny, gruppemedlemskap-runden, 2026-09-08, issue #164] «Gruppe av gruppe»-eksempelet
    // (forvaltningsområdet for samiske språk) som ekte data. Kjøres SIST av alle seedene: den er
    // avhengig av at BÅDE kommunene (OrganisasjonsregisterSeed) OG departementene (DepartementSeed,
    // som eier taggene) finnes, OG av at AnsvarligDepartement-tilbakefyllingen over har satt feltet
    // på de to rettskildene — uten det ville taggene ikke hatt noen eier å opprettes under.
    // Idempotent; hopper stille over det som mangler og RAPPORTERER det (se seedens klassekommentar).
    var samiskSeed = await SamiskSprakforvaltningSeed.SeedAsync(
        db,
        scope.ServiceProvider.GetRequiredService<VirksomhetsbegrepTjeneste>(),
        scope.ServiceProvider.GetRequiredService<StrukturkantTjeneste>(),
        scope.ServiceProvider.GetRequiredService<TekstTaggTjeneste>(),
        scope.ServiceProvider.GetRequiredService<VirksomhetOppslagTjeneste>());
    app.Logger.LogInformation(
        "Samisk språkforvaltning-seed: {Gruppebegrep} gruppebegrep, {Medlemskap} gruppemedlemskap, "
        + "{Tildelinger} myndighetstildelinger, {Navneformer} navneformer, {Tagger} tagger.",
        samiskSeed.AntallGruppebegrep, samiskSeed.AntallGruppemedlemskap,
        samiskSeed.AntallMyndighetstildelinger, samiskSeed.AntallNavneformer, samiskSeed.AntallTagger);
    foreach (var hoppet in samiskSeed.HoppetOver)
    {
        app.Logger.LogWarning("Samisk språkforvaltning-seed hoppet over: {Grunn}", hoppet);
    }

    // [Ny, issue #312 «Strukturmodell 7: områderegister», 2026-10-08] Fylker, kommuner, domstolstruktur, embetsområder
    // og helseregioner fra øyeblikksbildene i Seed/ (ingen nettverk) og inndelingsforskriften i korpus. Kjøres SIST:
    // kommunene (OrganisasjonsregisterSeed) og statsforvalterne/RHF-ene må finnes, og inndelingsforskriften må være
    // importert. Skriver til databasen ⇒ gated (CLAUDE.md §4), false i EmbeddedPostgresApiFixture. Idempotent på
    // stabil nøkkel (kode/orgnr/kantidentitet), og første kjøring er den eneste som skriver noe.
    if (app.Configuration.GetValue(OmraderegisterSeed.Konfignokkel, true))
    {
        var omradeSeed = await OmraderegisterSeed.SeedAsync(
            db,
            scope.ServiceProvider.GetRequiredService<StrukturkantTjeneste>(),
            scope.ServiceProvider.GetRequiredService<VirksomhetsbegrepTjeneste>());
        app.Logger.LogInformation(
            "Områderegister-seed: {Omrader} nye områder, {Kanter} nye kanter, {Virksomheter} nye virksomheter, "
            + "{Kommunenummer} kommunenummer fylt; {UtenRettssubjekt} kommuner uten rettssubjekt, {Uloste} uløste domstolnavn, "
            + "{Delte} kommuner delt mellom domssogn.",
            omradeSeed.NyeOmrader, omradeSeed.NyeKanter, omradeSeed.NyeVirksomheter, omradeSeed.KommunenummerFylt,
            omradeSeed.KommunerUtenRettssubjekt.Count, omradeSeed.UlosteDomstoler.Count, omradeSeed.DelteKommuner.Count);
        app.Logger.LogInformation(
            "Områderegister-seed: {Forslag} validerte domstolkanter gjort om til forslag, {Slettet} validerte navnebaserte "
            + "lagmannsrett-kanter slettet, {Utflatede} utflatede lagsogn → kommune-kanter slettet (#345).",
            omradeSeed.GjortTilForslag, omradeSeed.SlettedeKanter, omradeSeed.SlettedeUtflatedeKanter);
        foreach (var x in omradeSeed.Hoppet.Concat(omradeSeed.Navneavvik).Concat(omradeSeed.UlosteDomstoler))
        {
            app.Logger.LogWarning("Områderegister-seed: {Melding}", x);
        }
    }

    // [Ny, issue #429] De fem funnene fra saken (Seed/funn-429.json): funn 1 godkjent for publisering av Johann 2026-10-29, kontrollen
    // for lærere forklart bort, tre kandidater oppdaget. Skriver til databasen ⇒ gated (CLAUDE.md §4), false i EmbeddedPostgresApiFixture.
    // Idempotent på ekstern_nokkel: en rad som finnes, røres ikke.
    if (app.Configuration.GetValue(Funn.KonfignokkelSeedVedOppstart, true))
    {
        var funnSeed = await FunnSeed.SeedAsync(db);
        app.Logger.LogInformation("Funn-seed (#429): {Nye} nye, {Fantes} fantes fra før.", funnSeed.Nye, funnSeed.Fantes);
        foreach (var x in funnSeed.HoppetOver) app.Logger.LogWarning("Funn-seed (#429): {Melding}", x);
    }
}

// GUI-et spør om profilen for å vite om brukervelgeren skal vises i det hele tatt.
app.MapGet("/api/oppsett", () => Results.Ok(new { autentisering = autentiseringsprofil.ToString().ToLowerInvariant() }))
    .WithOpenApi()
    .WithName("HentOppsett")
    .WithSummary("Forteller klienten hvilken autentiseringsprofil serveren kjører.");

// Hvem er jeg — den eneste kilden til gjeldende bruker under Altinn-profilen.
app.MapGet("/api/meg", async (
        HttpRequest request, RegelIdeDbContext db, VirksomhetVisningsnavnTjeneste visningsnavn,
        CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        // IkkeInnloggetSvar, ikke Results.Unauthorized(): den siste har ingen kropp, og klienten
        // viser meldingen herfra når den er innlogget men ikke fikk noen brukerkonto.
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);

        var virksomhet = await db.Virksomheter.FirstAsync(v => v.Id == bruker.VirksomhetId, ct);
        // [ENDRET, registernavn-runden, 2026-09-08] Visningsnavn: identitetsbrikken i sidepanelet er
        // alltid synlig, og «BERGEN KOMMUNE» der ville vært en synlig forverring av at Navn nå er
        // registerets form. Faller tilbake på Navn, som overalt ellers.
        var visning = await visningsnavn.ForAsync(virksomhet.Id, ct) ?? virksomhet.Navn;
        return Results.Ok(new BrukerDto(bruker.Id, bruker.Navn, virksomhet.Id, visning, bruker.Rolle, bruker.AltinnBrukerId != null));
    })
    .WithOpenApi()
    .WithName("HentMeg")
    .WithSummary("Returnerer den innloggede brukeren, uavhengig av autentiseringsprofil.");

// Diagnostikk: viser claims i eget token, slik at første innlogging i tt02 avklarer hvilke
// identifikatorer runtime-tokenet faktisk inneholder (userid vs party-id vs fødselsnummer).
// Av som standard, og viser aldri andres claims enn innsenderens egne.
if (autentiseringsprofil is Autentiseringsprofil.Altinn
    && Altinninnstillinger.Les(app.Configuration).VisClaims)
{
    app.MapGet("/api/meg/claims", (HttpContext kontekst) =>
            kontekst.User.Identity?.IsAuthenticated is true
                ? Results.Ok(kontekst.User.Claims.Select(c => new { type = c.Type, verdi = c.Value }))
                : Results.Unauthorized())
        .WithName("HentMineClaims")
        .WithSummary("Diagnostikk for tt02-oppkobling. Krever RegelIde:Altinn:VisClaims=true.");
}

app.MapGet("/api/brukere", async (RegelIdeDbContext db, VirksomhetVisningsnavnTjeneste visningsnavn) =>
    {
        // Lister ALLE brukere (testbrukere OG ekte Altinn-brukere, se ErAltinnBruker) — brukt av to
        // ulike GUI-flater: brukervelgeren i identitetsbrikken (kun under testbruker-profilen, og
        // klienten filtrerer der bort ErAltinnBruker-rader selv, se BrukerContext.tsx) og den nye
        // brukerhåndteringssiden (/brukere), som skal vise alt uansett profil.
        var rader = await db.Brukere
            .Join(db.Virksomheter, b => b.VirksomhetId, v => v.Id, (b, v) => new { b, v })
            .OrderBy(x => x.b.Navn)
            .Select(x => new { x.b.Id, x.b.Navn, VirksomhetId = x.v.Id, VirksomhetNavn = x.v.Navn, x.b.Rolle, ErAltinn = x.b.AltinnBrukerId != null })
            .ToListAsync();
        // [ENDRET, registernavn-runden, 2026-09-08] Visningsnavn, ett oppslag for hele katalogen.
        var visning = await visningsnavn.AlleAsync();
        var brukere = rader.Select(r => new BrukerDto(
            r.Id, r.Navn, r.VirksomhetId,
            visning.GetValueOrDefault(r.VirksomhetId) ?? r.VirksomhetNavn, r.Rolle, r.ErAltinn));
        return Results.Ok(brukere);
    })
    .WithOpenApi()
    .WithName("HentBrukere")
    .WithSummary("Lister alle brukere (testbrukere og ekte Altinn-brukere) for GUI-ets brukervelger og brukerhåndteringssiden.");

app.MapPost("/api/brukere", async (
        OpprettBrukerRequest body, BrukerregisterTjeneste register, RegelIdeDbContext db,
        VirksomhetVisningsnavnTjeneste visningsnavn, CancellationToken ct) =>
    {
        try
        {
            var bruker = await register.OpprettAsync(body.Navn, body.Rolle, body.VirksomhetId, ct);
            var virksomhet = await db.Virksomheter.FirstAsync(v => v.Id == bruker.VirksomhetId, ct);
            var visning = await visningsnavn.ForAsync(virksomhet.Id, ct) ?? virksomhet.Navn;
            return Results.Created(
                $"/api/brukere/{bruker.Id}",
                new BrukerDto(bruker.Id, bruker.Navn, virksomhet.Id, visning, bruker.Rolle, false));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("OpprettBruker")
    .WithSummary("Oppretter en ny testbruker og tilordner den til en virksomhet (brukerhåndteringssiden).");

app.MapPut("/api/brukere/{id:guid}", async (
        Guid id, OppdaterBrukerRequest body, BrukerregisterTjeneste register, RegelIdeDbContext db,
        VirksomhetVisningsnavnTjeneste visningsnavn, CancellationToken ct) =>
    {
        try
        {
            var bruker = await register.OppdaterAsync(id, body.Rolle, body.VirksomhetId, ct);
            if (bruker is null) return Results.NotFound(new { feil = $"Ingen bruker med id '{id}'." });

            var virksomhet = await db.Virksomheter.FirstAsync(v => v.Id == bruker.VirksomhetId, ct);
            var visning = await visningsnavn.ForAsync(virksomhet.Id, ct) ?? virksomhet.Navn;
            return Results.Ok(new BrukerDto(bruker.Id, bruker.Navn, virksomhet.Id, visning, bruker.Rolle, bruker.AltinnBrukerId != null));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("OppdaterBruker")
    .WithSummary("Endrer rolle og virksomhetstilordning for en eksisterende bruker (test- eller Altinn-bruker).");

app.MapGet("/api/brukere/meg/tjeneste-visning", async (HttpRequest request, BrukerVisningsinnstillingTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        return Results.Ok(await tjeneste.HentAsync(bruker.Id, ct));
    })
    .WithOpenApi()
    .WithName("HentTjenesteVisningsinnstillinger")
    .WithSummary("Innlogget brukers foretrukne fanerekkefølge/-synlighet og accordion-rekkefølge/åpen-tilstand på " +
        "Tjeneste-siden (2026-08-27) — per bruker, ikke per tjeneste, se BrukerVisningsinnstillingEntitet. " +
        "Returnerer en dokumentert standardtilstand hvis brukeren ikke har lagret noe ennå.");

app.MapPut("/api/brukere/meg/tjeneste-visning", async (HttpRequest request, VisningsinnstillingInput body, BrukerVisningsinnstillingTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        return Results.Ok(await tjeneste.LagreAsync(bruker.Id, body, ct));
    })
    .WithOpenApi()
    .WithName("LagreTjenesteVisningsinnstillinger")
    .WithSummary("Lagrer innlogget brukers visningsinnstillinger for Tjeneste-siden (helt-erstatning, ikke inkrementell).");

app.MapGet("/api/virksomheter", async (
        RegelIdeDbContext db, VirksomhetVisningsnavnTjeneste visningsnavnTjeneste, CancellationToken ct) =>
    {
        // [ENDRET, registernavn-runden, 2026-09-08] Fyller visningsnavn. ETT ekstra spørsmål for hele
        // katalogen (ikke ett per rad) — dette er den delte kilden useVirksomheter.ts leser, så alle
        // eier-kolonner, velgere og taggetiketter får den lesbare formen fra samme sted.
        var visningsnavn = await visningsnavnTjeneste.AlleAsync(ct);
        var virksomheter = await db.Virksomheter.ToListAsync(ct);
        // [Ny, Johanns avgjørelse S3 på #397] «Hovedetterfølger ukjent» for nedlagte aktører, i ett oppslag.
        var hull = await EtterfolgerHull.HovedetterfolgerUkjentAsync(db, virksomheter.Where(v => v.Livsstatus == "nedlagt").Select(v => v.Id), ct);
        return virksomheter.Select(v => VirksomhetDto.FraEntitet(v, visningsnavn) with
        {
            HovedetterfolgerUkjent = v.Livsstatus == "nedlagt" && v.ErstattetAvId is null ? hull.Contains(v.Id) : null,
        });
    })
    .WithOpenApi()
    .WithName("HentVirksomheter")
    .WithSummary(
        "Lister virksomheter — hele virksomhetskatalogen (docs/20), ikke bare aktive tenanter. "
        + "'navn' er registerets egen form (#158); 'visningsnavn' er den lesbare formen UI-et skal vise.");

// [Ny, issue #397, 2026-10-27] Marker en aktør som duplikat ERSTATTET av en annen (eller angre med erstattetAvId = null). Ingenting slettes.
app.MapPost("/api/virksomheter/{id:guid}/erstattet-av", async (Guid id, ErstattetAvRequest body, HttpRequest request, RegelIdeDbContext db,
        CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var v = await AktorErstatning.SettAsync(db, id, body.ErstattetAvId, bruker.Navn, ct);
            return v is null ? Results.NotFound(new { feil = $"Ingen aktør med id '{id}'." }) : Results.Ok(VirksomhetDto.FraEntitet(v));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("SettErstattetAv")
    .WithSummary("Issue #397 — markerer aktøren som en duplikat erstattet av en annen ({ erstattetAvId }), eller angrer ({ erstattetAvId: null }). Ingenting slettes.");

app.MapPost("/api/virksomheter", async (
    OpprettVirksomhetRequest body, RegelIdeDbContext db, HttpRequest request, AktoridentitetTjeneste identitet,
    EksternNavneoppslagTjeneste eksternOppslag, VirksomhetsbegrepTjeneste virksomhetsbegrep, CancellationToken ct) =>
    {
        if (string.IsNullOrWhiteSpace(body.Navn))
        {
            return Results.BadRequest(new { feil = "Navn er påkrevd." });
        }
        // [Ny, issue #386] Grunnlaget valideres FØR aktøren opprettes, så et ugyldig grunnlag ikke etterlater en aktør uten navneform.
        Utsagnsgrunnlag? grunnlag = null;
        string? bruker = null;
        if (body.Grunnlag is not null)
        {
            var b = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
            if (b is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
            bruker = b.Navn;
            grunnlag = body.Grunnlag.TilGrunnlag();
            if (body.NavnFraNavnekandidatId is { } kid && grunnlag.Grunnlag == Utsagnsgrunnlag.Hjemmel)
            {
                var k = await db.Navnekandidater.FirstOrDefaultAsync(x => x.Id == kid, ct);
                if (k is null) return Results.BadRequest(new { feil = $"Fant ingen navnekandidat med id '{kid}'. Ingen gjettet fallback." });
                grunnlag = grunnlag with { HjemmelRettskildeId = k.RettskildeId, HjemmelEid = k.NodeEid };
            }
            try { await identitet.ValiderAsync(grunnlag, ct); }
            catch (ArgumentException ex) { return Results.BadRequest(new { feil = ex.Message }); }
        }
        if (body.OverordnetEnhetId is { } overordnetId && !await db.Virksomheter.AnyAsync(v => v.Id == overordnetId, ct))
        {
            return Results.BadRequest(new { feil = $"Fant ingen virksomhet med id '{overordnetId}' å knytte til. Ingen gjettet fallback." });
        }
        var virksomhet = new Virksomhet
        {
            Id = Guid.NewGuid(),
            Navn = body.Navn.Trim(),
            Organisasjonsnummer = null,
            Forvaltningsniva = null,
            OverordnetEnhetId = body.OverordnetEnhetId,
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
            Aktiv = true,
        };
        db.Virksomheter.Add(virksomhet);
        await db.SaveChangesAsync(ct);

        // [Ny, issue #194] Samme "alle virksomheter må jo ha en navneform"-mekanisme som
        // fra-brreg-veien (#158, se kommentaren der) — nå OGSÅ for den manuelle "kun navn"-opprettelsen,
        // som tidligere ikke gjorde noe SNL-oppslag i det hele tatt. Synkront (blokkerer opprettelsen til
        // svaret er mottatt), samme mønster som fra-brreg. Ingen gjettet fallback hvis SNL ikke bekrefter
        // — virksomheten opprettes uansett, bare uten auto-opprettet navneform.
        var snl = await eksternOppslag.SlaOppSnlAsync(virksomhet.Navn, ct);
        if (snl.Treff && !string.IsNullOrWhiteSpace(snl.BekreftetNavn))
        {
            // [navneformgrunn-runden, 2026-09-07] `'gjeldende'` er her et EKTE signal, ikke en gjetning:
            // SNL har nettopp BEKREFTET at dette er virksomhetens normalt skrevne, gjeldende navn
            // (snl.Treff && BekreftetNavn) — nøyaktig det `'gjeldende'` betyr. Rader som ble opprettet
            // FØR denne runden får fortsatt ingen verdi (NULL = uspesifisert), det er kun nye,
            // SNL-bekreftede navneformer som merkes.
            await virksomhetsbegrep.OpprettVirksomhetsbegrepAsync(
                virksomhet.Id, snl.BekreftetNavn, "manuell-opprettelse", snl.EksternUrl,
                navneformgrunn: "gjeldende", ct: ct);
        }

        // [Ny, issue #386, Johanns tillegg 2026-10-23] Navnet blir gjeldende navneform med grunnlaget og statusen fra veiviseren.
        if (grunnlag is not null)
        {
            await identitet.RegistrerNavnetSomGjeldendeAsync(virksomhet.Id, grunnlag, bruker!, ct);
        }

        return Results.Created($"/api/virksomheter/{virksomhet.Id}", await VirksomhetDto.FraEntitetAsync(virksomhet, db, ct));
    })
    .WithOpenApi()
    .WithName("OpprettVirksomhet")
    .WithSummary(
        "Oppretter en virksomhet med KUN navn, ingen organisasjonsnummer — for aktører uten egen " +
        "Brreg-registrering (f.eks. Kystvakten som del av Forsvaret), se OpprettVirksomhetRequest. " +
        "Foreslår automatisk en navneform fra SNL ved bekreftet treff (#194, samme mekanisme som fra-brreg).");

app.MapPut("/api/virksomheter/{id:guid}/forvaltningsniva", async (Guid id, SettForvaltningsnivaRequest body, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var virksomhet = await db.Virksomheter.FirstOrDefaultAsync(v => v.Id == id, ct);
        if (virksomhet is null) return Results.NotFound(new { feil = $"Ingen virksomhet med id '{id}'." });

        // Validert mot KL-FORVALTNINGSNIVA (docs/20) i stedet for en hardkodet liste her — samme
        // "kodelisten ER sannheten, ikke en kopi av den i kode"-prinsipp som resten av appen. NULL
        // (tilbake til "ikke satt") er alltid gyldig — docs/20 §7.2: feltet skal kunne stå tomt.
        // [ENDRET, barnehagedemoen PR 1] Sjekken er flyttet til Forvaltningsnivaer.ErGyldigAsync, så seed og test bruker samme regel.
        if (body.Forvaltningsniva is not null)
        {
            if (!await Forvaltningsnivaer.ErGyldigAsync(db, body.Forvaltningsniva, ct))
            {
                return Results.BadRequest(new { feil = $"'{body.Forvaltningsniva}' er ikke en gyldig kode i KL-FORVALTNINGSNIVA." });
            }
        }

        virksomhet.Forvaltningsniva = body.Forvaltningsniva;
        await db.SaveChangesAsync(ct);
        return Results.Ok(await VirksomhetDto.FraEntitetAsync(virksomhet, db, ct));
    })
    .WithOpenApi()
    .WithName("SettVirksomhetForvaltningsniva")
    .WithSummary("Setter Forvaltningsnivå — validert mot KL-FORVALTNINGSNIVA-kodelisten (docs/20 §7.2: aldri gjettet automatisk).");

// [Ny, issue #310 «nodetype-akse», docs/33 §4.1] Aktørtypen settes av et menneske — automatisk kun for
// KOMM/FYLK (migrasjonen, OrganisasjonsregisterSeed og fra-brreg). Lukket vokabular (Nodetyper.Aktortyper,
// CHECK ck_virksomheter_aktortype), ikke en kodeliste: tre verdier som modellen selv er bygget rundt, ikke
// noe en forvalter skal kunne utvide. NULL (tilbake til uavklart) er alltid gyldig.
app.MapPut("/api/virksomheter/{id:guid}/aktortype", async (Guid id, SettAktortypeRequest body, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var virksomhet = await db.Virksomheter.FirstOrDefaultAsync(v => v.Id == id, ct);
        if (virksomhet is null) return Results.NotFound(new { feil = $"Ingen virksomhet med id '{id}'." });
        if (!Nodetyper.ErGyldigAktortype(body.Aktortype))
        {
            return Results.BadRequest(new
            {
                feil = $"'{body.Aktortype}' er ikke en gyldig aktørtype. Gyldige verdier: "
                    + $"{string.Join(", ", Nodetyper.Aktortyper)} (eller null for uavklart).",
            });
        }
        // [Ny, issue #353] Ordningstypen bare på en ordning (CHECK ck_virksomheter_ordningstype). Ingen gjettet verdi.
        if (!Nodetyper.ErGyldigOrdningstype(body.Aktortype, body.Ordningstype))
        {
            return Results.BadRequest(new
            {
                feil = $"Ordningstypen '{body.Ordningstype}' er bare gyldig sammen med aktørtypen 'ordning', og må være en av "
                    + $"{string.Join(", ", Nodetyper.Ordningstyper)} (eller null = ikke angitt).",
            });
        }
        virksomhet.Aktortype = body.Aktortype;
        virksomhet.Ordningstype = body.Ordningstype;
        await db.SaveChangesAsync(ct);
        return Results.Ok(await VirksomhetDto.FraEntitetAsync(virksomhet, db, ct));
    })
    .WithOpenApi()
    .WithName("SettVirksomhetAktortype")
    .WithSummary("Issue #310 — setter aktørtypen (rettssubjekt|organ|organisatorisk_enhet|ordning, eller null = uavklart). " +
        "[#353] Ordningstypen (trygdeordning|fond|tilskuddsordning) bare sammen med ordning.");

app.MapGet("/api/virksomheter/brreg-sok", async (string? q, BrregKlient klient, CancellationToken ct) =>
    {
        if (string.IsNullOrWhiteSpace(q)) return Results.Ok(Array.Empty<BrregEnhetDto>());
        var treff = await klient.SokAsync(q, ct: ct);
        return Results.Ok(treff.Select(BrregEnhetDto.FraBrregEnhet));
    })
    .WithOpenApi()
    .WithName("SokBrreg")
    .WithSummary("Fritekstsøk mot Brønnøysundregistrenes Enhetsregister — for å finne virksomheter som mangler i katalogen (docs/13-backlog.md §9).");

app.MapPost("/api/virksomheter/fra-brreg", async (
    OpprettVirksomhetFraBrregRequest body, BrregKlient klient, RegelIdeDbContext db,
    EksternNavneoppslagTjeneste eksternOppslag, VirksomhetsbegrepTjeneste virksomhetsbegrep, CancellationToken ct) =>
    {
        var rentOrgnr = body.Organisasjonsnummer.Replace(" ", "");
        if (await db.Virksomheter.AnyAsync(v => v.Organisasjonsnummer == rentOrgnr, ct))
        {
            return Results.Conflict(new { feil = $"Virksomhet med organisasjonsnummer '{rentOrgnr}' finnes allerede i katalogen." });
        }
        var enhet = await klient.HentPaOrgnrAsync(rentOrgnr, ct);
        if (enhet is null)
        {
            return Results.NotFound(new { feil = $"Fant ingen enhet med organisasjonsnummer '{rentOrgnr}' i Brreg." });
        }

        // [LÅST, docs/20 §4/§7.2] Forvaltningsniva settes ALDRI ut fra Brreg-data (orgForm/sektorkode)
        // — starter blankt, Johann fyller inn manuelt. Samme regel som gjelder katalogseeding, nå
        // også for enkeltopprettelse via dette endepunktet.
        //
        // [LÅST, issue #158] Navn beholdes UENDRET i Brregs egen (ofte VERSALE) rå form — det ER den
        // korrekte, autoritative registreringen, IKKE en feil å normalisere. Se navneform-oppslaget
        // under i stedet.
        var virksomhet = new Virksomhet
        {
            Id = Guid.NewGuid(),
            Navn = enhet.Navn,
            Organisasjonsnummer = enhet.Organisasjonsnummer,
            OrganisasjonsformKode = enhet.Organisasjonsform?.Kode,
            Sektorkode = enhet.InstitusjonellSektorkode?.Kode,
            Forvaltningsniva = null,
            // [Ny, issue #310] Den ENESTE automatiske aktørtypen: KOMM/FYLK → rettssubjekt (entydig).
            Aktortype = Nodetyper.UtledAktortypeAutomatisk(enhet.Organisasjonsform?.Kode, forvaltningsniva: null),
            OverordnetEnhetId = enhet.OverordnetEnhet is { } morOrgnr
                ? await db.Virksomheter.Where(v => v.Organisasjonsnummer == morOrgnr).Select(v => (Guid?)v.Id).FirstOrDefaultAsync(ct)
                : null,
            SistBrregSynkronisert = DateOnly.FromDateTime(DateTime.UtcNow),
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
            Aktiv = true,
        };
        db.Virksomheter.Add(virksomhet);
        if (!string.IsNullOrWhiteSpace(enhet.Hjemmeside))
        {
            db.VirksomhetNettsider.Add(new VirksomhetNettsideEntitet
            {
                Id = Guid.NewGuid(), VirksomhetId = virksomhet.Id, Url = enhet.Hjemmeside, Type = "Hovedside",
            });
        }
        await db.SaveChangesAsync(ct);

        // [Ny, issue #158] "Alle virksomheter må jo ha en navneform" (Johann) — slå opp Brreg-navnet i
        // SNL (samme mekanisme som navnekandidat-klassifiseringen bruker, docs/31 — IKKE en ny,
        // parallell SNL-klient) og, KUN ved et bekreftet institusjonstreff, opprett en navneform med
        // SNLs egen normalt skrevne form. Ingen gjettet/algoritmisk versalisering av Brreg-strengen som
        // fallback hvis SNL ikke bekrefter — raden står da uten auto-opprettet navneform.
        var snl = await eksternOppslag.SlaOppSnlAsync(enhet.Navn, ct);
        if (snl.Treff && !string.IsNullOrWhiteSpace(snl.BekreftetNavn))
        {
            // Samme «SNL bekreftet = gjeldende, ikke gjettet»-resonnement som i den manuelle
            // opprettelsesveien over.
            await virksomhetsbegrep.OpprettVirksomhetsbegrepAsync(
                virksomhet.Id, snl.BekreftetNavn, "brreg-import", snl.EksternUrl,
                navneformgrunn: "gjeldende", ct: ct);
        }

        return Results.Created($"/api/virksomheter/{virksomhet.Id}", await VirksomhetDto.FraEntitetAsync(virksomhet, db, ct));
    })
    .WithOpenApi()
    .WithName("OpprettVirksomhetFraBrreg")
    .WithSummary(
        "Oppretter en ny Virksomhet-rad fra et Brreg-oppslag på organisasjonsnummer (docs/13-backlog.md §9). " +
        "Navn beholdes i Brregs rå form (#158); foreslår automatisk en navneform fra SNL ved bekreftet treff.");

app.MapGet("/api/virksomheter/{id:guid}/slett-oversikt", async (Guid id, VirksomhetSlettTjeneste tjeneste, CancellationToken ct) =>
    {
        var oversikt = await tjeneste.HentOversiktAsync(id, ct);
        return oversikt is null
            ? Results.NotFound(new { feil = $"Ingen virksomhet med id '{id}'." })
            : Results.Ok(oversikt);
    })
    .WithOpenApi()
    .WithName("HentVirksomhetSlettOversikt")
    .WithSummary(
        "issue #157 — oversikt over ALT som rammes av en kaskadesletting av denne virksomheten (antall " +
        "per entitetstype), til bekreftelsesdialogen FØR selve DELETE-kallet. Sletter ingenting selv.");

app.MapDelete("/api/virksomheter/{id:guid}", async (Guid id, bool? bekreft, VirksomhetSlettTjeneste tjeneste, CancellationToken ct) =>
    {
        // [LÅST, issue #157] "Ingen stille destruksjon" — uten et eksplisitt ?bekreft=true fra brukeren
        // (etter at frontend har vist HentVirksomhetSlettOversikt) skjer INGEN sletting her, uansett om
        // virksomheten har koblinger eller ikke. Samme prinsipp som resten av appen (docs/13-backlog.md).
        if (bekreft != true)
        {
            var oversikt = await tjeneste.HentOversiktAsync(id, ct);
            return oversikt is null
                ? Results.NotFound(new { feil = $"Ingen virksomhet med id '{id}'." })
                : Results.BadRequest(new
                {
                    feil = "Bekreftelse mangler — kall med ?bekreft=true etter at brukeren har sett oversikten.",
                    oversikt,
                });
        }

        var resultat = await tjeneste.SlettAsync(id, ct);
        return resultat.Utfall switch
        {
            VirksomhetSlettUtfall.Slettet => Results.NoContent(),
            VirksomhetSlettUtfall.FinnesIkke => Results.NotFound(new { feil = $"Ingen virksomhet med id '{id}'." }),
            VirksomhetSlettUtfall.BlokkertAvPublisertReferanse => Results.Conflict(new { feil = resultat.Detalj }),
            VirksomhetSlettUtfall.BlokkertAvUkjentReferanse => Results.Conflict(new { feil = resultat.Detalj }),
            _ => Results.Problem("Ukjent utfall."),
        };
    })
    .WithOpenApi()
    .WithName("SlettVirksomhet")
    .WithSummary(
        "issue #157 — kaskadesletter en virksomhet og ALT tilknyttet (tjenester, rettskilder, begreper, " +
        "brukere, m.fl.), men KUN når ?bekreft=true er satt eksplisitt. Blokkerer (uten å slette noe) " +
        "ved publiserte tekst-tagg-referanser eller en uforutsett referanse fra en annen virksomhets data.");

app.MapGet("/api/konfigurasjon/tagg-kinds", async (RegelIdeDbContext db) =>
        (await db.TaggKindKonfigurasjoner.Where(k => k.Aktiv).OrderBy(k => k.Sorteringsrekkefolge).ToListAsync())
            .Select(TaggKindKonfigurasjonDto.FraEntitet))
    .WithOpenApi()
    .WithName("HentTaggKindKonfigurasjon")
    .WithSummary("Lister aktive tag-kinds (2026-07-25, erstatter en tidligere hardkodet liste i frontend/backend).");

// [ENDRET, issue #311] ?kategori=R|K|M|O|A|G|I|T avgrenser til én kategori. Uten parameter: alle typene.
app.MapGet("/api/konfigurasjon/relasjonstyper", async (string? kategori, RegelIdeDbContext db) =>
        (await db.RelasjonsTypeKonfigurasjoner
            .Where(k => k.Aktiv && (kategori == null || k.Kategori == kategori))
            .OrderBy(k => k.Kategori).ThenBy(k => k.Sorteringsrekkefolge).ToListAsync())
            .Select(RelasjonsTypeKonfigurasjonDto.FraEntitet))
    .WithOpenApi()
    .WithName("HentRelasjonsTypeKonfigurasjon")
    .WithSummary("Lister aktive typekoder for strukturkanter (docs/29 §Del C, docs/33 §4.3), valgfritt for én kategori — samme mønster som GET /api/konfigurasjon/tagg-kinds.");

// [Ny, fler-verdi-departement, 2026-09-04] Løser HVER streng i en rettskildes AnsvarligDepartement-liste
// til sin egen AnsvarligDepartementLenkeDto (departement + løst Virksomhet-id, eller null — «ingen
// gjettet fallback») — erstatter det tidligere ENKELT-oppslaget (repo.FinnVirksomhetIdForNavnAsync ble
// før kalt maks én gang per rettskilde, siden feltet var én streng). Brukt av GET/PATCH-endepunktene
// under som returnerer RettskildeDetalj. Tom liste for r.AnsvarligDepartement == null (uendret "ingen
// data"-betydning).
static async Task<List<AnsvarligDepartementLenkeDto>> LosAnsvarligDepartementLenkerAsync(
    List<string>? departementer, RettskildeRepository repo)
{
    if (departementer is null) return [];
    var resultat = new List<AnsvarligDepartementLenkeDto>(departementer.Count);
    foreach (var departement in departementer)
    {
        resultat.Add(new AnsvarligDepartementLenkeDto(departement, await repo.FinnVirksomhetIdForNavnAsync(departement)));
    }
    return resultat;
}

// [Ny, fastsatt-av-runden, 2026-09-10, issue #215] Løser «Fastsatt av»-organnavnet til en virksomhet
// ved LESING, samme mønster som departement-lenkene over. Går via navneformene i tillegg til
// registernavnet: Brreg-formen kan ha en parentes («NORGES VASSDRAGS- OG ENERGIDIREKTORAT (NVE)») som
// Lovdatas skrivemåte ikke har. null når navnet ikke gir ETT entydig treff — teksten vises da uten
// lenke, aldri koblet til nærmeste treff.
static Task<Guid?> LosFastsattAvVirksomhetAsync(string? organnavn, VirksomhetOppslagTjeneste oppslag, CancellationToken ct)
    => organnavn is null ? Task.FromResult<Guid?>(null) : oppslag.FinnVirksomhetIdForNavnEllerNavneformAsync(organnavn, ct);

var rettskilder = app.MapGroup("/api/rettskilder").WithOpenApi();

rettskilder.MapGet("/", async (Guid? virksomhetId, bool? inkluderIrrelevante, RettskildeRepository repo, DisposisjonstypeTjeneste disposisjon,
        CancellationToken ct) =>
    {
        // [ENDRET, issue #395] Med kildeform og disposisjonstyper, for filteret i RettskilderListe.tsx. Ett ekstra oppslag for hele lista.
        var typer = await disposisjon.TyperPerRettskildeAsync(ct);
        return (await repo.AlleRettskilderAsync(virksomhetId, inkluderIrrelevante ?? false))
            .Select(r => RettskildeSammendrag.FraEntitet(r, typer));
    })
    .WithName("HentAlleRettskilder")
    .WithSummary("Lister rettskilder (åpne data — kun Status != 'Utkast'). " +
        "?virksomhetId snevrer inn til én virksomhets bidrag; utelatt viser alt (delt + alle virksomheter). " +
        "?inkluderIrrelevante=true tar med ErIrrelevant-markerte rettskilder, som ellers ekskluderes stille.")
    .WithDescription("IrrelevantKommentar er med i sammendraget (siden 2026-09-02, issue #114) slik at " +
        "«Utenfor korpuset»-fanen i RettskilderListe.tsx kan vise begrunnelsen uten et ekstra oppslag per rad.");

// [Ny, issue #256, 2026-09-10, RETTET etter live-verifisering] Batch-oppslag for et KONKRET sett IDer
// — for sider som allerede kjenner IDene fra en annen kilde (f.eks. en kandidatliste) og bare trenger
// titler, uten å hente hele det synlige korpuset (5899 rader, 2,6 MB, 1,9 s målt live). Forsøkt FØRST
// som en GET med repeterte ?ider=-parametre — feilet live: virksomhet-kandidatsidens Venter-kø alene
// spenner over 190+ DISTINKTE rettskilder, og querystringen ble lang nok til at Kestrel avviste
// forespørselen (`net::ERR_FAILED`, ingen ordentlig HTTP-statuskode i det hele tatt — verifisert i
// nettleserpanelet). POST med ID-ene i body har ingen slik lengdegrense.
rettskilder.MapPost("/oppslag", async (RettskildeIderRequest body, RettskildeRepository repo) =>
        (await repo.AlleRettskilderAsync(ider: body.Ider)).Select(RettskildeSammendrag.FraEntitet))
    .WithName("HentRettskilderForIder")
    .WithSummary("Batch-oppslag: rettskilde-sammendrag for nøyaktig de oppgitte IDene, ingen andre. " +
        "POST (ikke GET) fordi settet kan bli for stort for en querystring — se issue #256.");

rettskilder.MapGet("/departementer", async (RettskildeRepository repo) => await repo.DistinkteDepartementerAsync())
    .WithName("HentDistinkteDepartementer")
    .WithSummary("Distinkte AnsvarligDepartement-verdier fra korpuset (samme synlighetsfilter som GET /, " +
        "ekskl. irrelevant-markerte/kladder/referanse-stubber), sortert alfabetisk. Én verdi per departement — " +
        "en rad med flere departementer (delt ansvar) bidrar med ETT element per departement, ikke én sammensatt streng.")
    .WithDescription("[Ny, issue #193] Opprinnelig grunnlaget for departement-filterets nedtrekksliste i " +
        "RettskilderListe.tsx — den nedtrekkslisten er FJERNET (fler-verdi-departement-runden, 2026-09-04, " +
        "Johanns eksplisitte designvalg: departement→lov→forskrift-hierarki-fanen ER navigasjonsmekanismen på " +
        "departement-nivå), men endepunktet selv er beholdt (avledet fra faktiske data, ikke en hardkodet kodeliste).");

rettskilder.MapGet("/hjemmelrelasjoner", async (RettskildeRepository repo) => await repo.AlleHjemmelrelasjonerAsync())
    .WithName("HentAlleHjemmelrelasjoner")
    .WithSummary("Bulk-variant av /{id}/hjemmel-for — ALLE (forskrift, lov)-hjemmelrelasjoner i korpuset i ett kall.")
    .WithDescription("[Ny, issue #193] For departement→lov→forskrift-hierarkiet i RettskilderListe.tsx — unngår " +
        "ett /hjemmel-for-kall per lov (N+1). Samme RettskildeHjemmelEntitet-tabell/-relasjon som " +
        "/{id}/hjemmel og /{id}/hjemmel-for allerede eksponerer per rettskilde, ingen ny relasjonsmodell.");

rettskilder.MapGet("/{id:guid}", async (Guid id, RettskildeRepository repo,
        VirksomhetOppslagTjeneste virksomhetOppslag, CancellationToken ct) =>
    {
        var r = await repo.FinnAsync(id);
        if (r is null) return Results.NotFound(new { feil = $"Ingen rettskilde med id '{id}'." });

        var departementLenker = await LosAnsvarligDepartementLenkerAsync(r.AnsvarligDepartement, repo);
        var fastsattAv = await LosFastsattAvVirksomhetAsync(r.FastsattAvOrgannavn, virksomhetOppslag, ct);
        return Results.Ok(RettskildeDetalj.FraEntitet(r, departementLenker, fastsattAv));
    })
    .WithName("HentRettskilde")
    .WithSummary("Henter full metadata + kanonisk AKN-XML for én rettskilde.");

// [Ny, barnehagedemoen PR 6] AKN-eksport av én rettskilde som XML-fil (også et kommunalt reglement, se KommunaltReglementParser).
rettskilder.MapGet("/{id:guid}/akn", async (Guid id, RettskildeRepository repo) =>
    {
        var r = await repo.FinnAsync(id);
        if (r is null) return Results.NotFound(new { feil = $"Ingen rettskilde med id '{id}'." });
        if (string.IsNullOrEmpty(r.AknXml)) return Results.NotFound(new { feil = "Rettskilden har ingen AKN." });
        return Results.Text(r.AknXml, "application/akn+xml", System.Text.Encoding.UTF8);
    })
    .WithName("HentRettskildeAkn")
    .WithSummary("Barnehagedemoen PR 6 — AKN 3.0 (LegalDocML) for én rettskilde.");

rettskilder.MapGet("/{id:guid}/kilde", async (Guid id, RettskildeRepository repo) =>
    {
        var r = await repo.FinnAsync(id);
        if (r is null) return Results.NotFound(new { feil = $"Ingen rettskilde med id '{id}'." });
        if (r.Innhold is null)
        {
            // Bekreftet forventet, ikke en feil — se RettskildeEntitet.Innhold sin doc-kommentar:
            // KUN populert for dokumenter (re)importert siden PR #84/del B (2026-09-02). En rad som
            // ikke har vært gjennom en Ny/NyVersjon/Uendret-import etter det har ennå ingen rå kilde
            // lagret — 404 (ikke 200 med tom streng) slik at klienten kan skille "ingen kilde ennå" fra
            // "kilden er en tom fil".
            return Results.NotFound(new { feil = "Ingen rå kilde-HTML lagret for denne rettskilden ennå (importert før PR #84, eller en referanse-stub)." });
        }
        // Samme UTF-8-antagelse som resten av Lovdata-pipelinen (LovdataKonverterer/RaaHtml) — kilde-
        // HTML-en ble allerede dekodet til UTF-8 FØR den ble lagret, se KonverteringResultat.RaaHtml.
        return Results.Text(Encoding.UTF8.GetString(r.Innhold), "text/html; charset=utf-8");
    })
    .WithName("HentRettskildeKilde")
    .WithSummary("«Vis kilde» (issue #131) — returnerer den rå, uendrede Lovdata-HTML-en (evt. annen " +
        "originalkilde) rettskilden ble importert fra, som tekst. 404 når RettskildeEntitet.Innhold " +
        "ikke er satt (ikke resynket siden PR #84, eller en referanse-stub).");

rettskilder.MapPatch("/{id:guid}/metadata", async (Guid id, HttpRequest request, OppdaterRettskildeMetadataRequest body,
        RettskildeRepository repo, RegelIdeDbContext db, VirksomhetOppslagTjeneste virksomhetOppslag, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        var oppdatert = await repo.OppdaterMetadataAsync(
            id, body.Kortnavn, body.Utgiver, body.InterntDokNr, body.Revisjonsnr, body.VedtattAv,
            body.Vedtaksdato, body.GyldigTil, body.KonsolidertDato, bruker.Navn);
        if (oppdatert is null) return Results.NotFound(new { feil = $"Ingen rettskilde med id '{id}'." });

        var departementLenker = await LosAnsvarligDepartementLenkerAsync(oppdatert.AnsvarligDepartement, repo);
        var fastsattAv = await LosFastsattAvVirksomhetAsync(oppdatert.FastsattAvOrgannavn, virksomhetOppslag, ct);
        return Results.Ok(RettskildeDetalj.FraEntitet(oppdatert, departementLenker, fastsattAv));
    })
    .WithName("OppdaterRettskildeMetadata")
    .WithSummary("Oppdaterer redigerbar metadata (Kortnavn/Utgiver/InterntDokNr/Revisjonsnr/VedtattAv/" +
        "Vedtaksdato/GyldigTil/KonsolidertDato). Eli er ALLTID skrivebeskyttet, aldri i denne requesten.");

rettskilder.MapPatch("/{id:guid}/irrelevant", async (Guid id, HttpRequest request, OppdaterRettskildeIrrelevantRequest body,
        RettskildeRepository repo, RegelIdeDbContext db, VirksomhetOppslagTjeneste virksomhetOppslag, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        var oppdatert = await repo.OppdaterIrrelevantAsync(id, body.ErIrrelevant, body.IrrelevantKommentar, bruker.Navn);
        if (oppdatert is null) return Results.NotFound(new { feil = $"Ingen rettskilde med id '{id}'." });

        var departementLenker = await LosAnsvarligDepartementLenkerAsync(oppdatert.AnsvarligDepartement, repo);
        var fastsattAv = await LosFastsattAvVirksomhetAsync(oppdatert.FastsattAvOrgannavn, virksomhetOppslag, ct);
        return Results.Ok(RettskildeDetalj.FraEntitet(oppdatert, departementLenker, fastsattAv));
    })
    .WithName("OppdaterRettskildeIrrelevant")
    .WithSummary("Setter/fjerner header-nivå «irrelevant for regel-ide»-markering + fritekstkommentar. " +
        "Menneskelig, eksplisitt valg — ALDRI utledet fra tittelmønster e.l.");

rettskilder.MapGet("/{id:guid}/noder", async (Guid id, RettskildeRepository repo) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen rettskilde med id '{id}'." });
        var noder = await repo.NoderForAsync(id);
        return Results.Ok(noder.Select(RettskildeNodeDto.FraEntitet));
    })
    .WithName("HentRettskildeNoder")
    .WithSummary("Henter hele nodetreet (flat liste, eId+parentNodeId) for tre-navigasjon.");

// eId gis som query-parameter, ikke rutesegment — en eId er en full ELI-URI ("https://…/§1-1/ledd-1")
// med både "://" og flere skråstreker, som er upraktisk/tvetydig i selve URL-stien.
rettskilder.MapGet("/{id:guid}/noder/oppslag", async (Guid id, string eid, RettskildeRepository repo) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen rettskilde med id '{id}'." });
        var node = await repo.FinnNodeAsync(id, eid);
        return node is null
            ? Results.NotFound(new { feil = $"Ingen node med eId '{eid}' i rettskilde '{id}'." })
            : Results.Ok(RettskildeNodeDto.FraEntitet(node));
    })
    .WithName("HentRettskildeNode")
    .WithSummary("Henter én node (kapittel/underinndeling/paragraf/ledd/punkt) ved eId.");

rettskilder.MapGet("/{id:guid}/referanser", async (Guid id, RettskildeRepository repo) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen rettskilde med id '{id}'." });
        var referanser = await repo.ReferanserForAsync(id);
        return Results.Ok(referanser.Select(RettskildeReferanseDto.FraEntitet));
    })
    .WithName("HentRettskildeReferanser")
    .WithSummary("Henter kryssreferansene funnet i løpeteksten (interne og eksterne).");

rettskilder.MapGet("/{id:guid}/hjemmel", async (Guid id, RettskildeRepository repo) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen rettskilde med id '{id}'." });
        var hjemler = await repo.HjemlerForAsync(id);
        return Results.Ok(hjemler.Select(RettskildeHjemmelDto.FraEntitet));
    })
    .WithName("HentRettskildeHjemmel")
    .WithSummary("Henter Hjemmel-referansene fra header-metadatafeltet <dt class=\"basedOn\"> (2026-08-30) — " +
        "hvilke(n) paragraf(er) i hvilken lov denne rettskilden (typisk en forskrift) er hjemlet i. " +
        "Tom liste for enhver rettskilde uten feltet (bekreftet KUN forskrifter i fixture-korpuset).");

rettskilder.MapGet("/{id:guid}/hjemmel-for", async (Guid id, RettskildeRepository repo) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen rettskilde med id '{id}'." });
        return Results.Ok(await repo.HjemletForAsync(id));
    })
    .WithName("HentRettskildeHjemmelFor")
    .WithSummary("Motsatt retning av /hjemmel — hvilke forskrifter er hjemlet i DENNE rettskilden (typisk en lov). " +
        "Tom liste for en rettskilde ingen andre rettskilder er hjemlet i.");

rettskilder.MapGet("/{id:guid}/endringer", async (Guid id, RettskildeRepository repo) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen rettskilde med id '{id}'." });
        var endringer = await repo.EndringerForAsync(id);
        return Results.Ok(endringer.Select(RettskildeEndringDto.FraEntitet));
    })
    .WithName("HentRettskildeEndringer")
    .WithSummary("Henter Endring-referansene fra header-metadatafeltet <dt class=\"changesToDocuments\">Endrer</dt> " +
        "(rettskildedetalj-fikser, 2026-09-02) — hvilke(t) andre dokument(er) DENNE rettskilden endrer. " +
        "Tom liste for enhver rettskilde uten feltet.");

// [Ny, nemnd/sekretariat-runden, 2026-09-09] Motstykket til virksomhetssiden: hvilke strukturutsagn er
// HJEMLET i denne rettskilden. Uten dette var en hjemmel bare synlig fra virksomhetssiden, og docs/32 §3 S1
// («hvem forvalter loven, og i hvilken egenskap») kunne ikke stilles fra bestemmelsen den står i.
// [ENDRET, issue #311] Var /{id}/virksomhetsrelasjoner (bare R-relasjoner). Nå alle kategorier — tildelinger,
// medlemskap og kompetanse hjemlet i loven hører like mye hjemme her som relasjonene.
rettskilder.MapGet("/{id:guid}/strukturkanter", async (Guid id, bool? visAvviste, StrukturkantTjeneste tjeneste, CancellationToken ct) =>
        Results.Ok((await tjeneste.HentForHjemmelRettskildeAsync(id, ct, visAvviste ?? false)).Select(StrukturkantDto.FraVisning)))
    .WithOpenApi()
    .WithName("HentStrukturkanterHjemletIRettskilde")
    .WithSummary("Issue #311 — strukturkanter (alle kategorier) som denne rettskilden er oppgitt som hjemmel for. " +
        "Kanter med bare kilde utenfor korpus er ikke med — de hører per definisjon ikke til noen rettskilde. " +
        "[Ny, #313/#374] Avviste forslag er med bare med ?visAvviste=true.");

// [Ny, issue #313 «Strukturmodell 8»] Last konverteringsresultatet for én rettskilde inn som forslag (maskinelt_foreslatt) gjennom den
// felles skriveveien (StrukturkantTjeneste.OpprettAsync). Idempotent: en ny kjøring lager ingen duplikater og foreslår ikke avviste på nytt.
rettskilder.MapPost("/{id:guid}/strukturforslag", async (Guid id, string? lag, HttpRequest request, RegelIdeDbContext db,
        RegelIde.Data.Strukturkonvertering.StrukturforslagTjeneste laster, IServiceProvider tjenester, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var grunnlag = await laster.ByggGrunnlagAsync(id, ct);
            switch (lag ?? "monster")
            {
                case "monster":
                {
                    var dok = new RegelIde.Data.Strukturkonvertering.MonsterStrukturkonverterer().Konverter(grunnlag);
                    return Results.Ok(await laster.LastAsync(id, dok, "monster", "monster:ukjent", bruker.Navn, ct));
                }
                case "ki":
                {
                    var ki = tjenester.GetRequiredService<RegelIde.Data.Strukturkonvertering.KiStrukturkonverterer>();
                    var res = await ki.KonverterMedRapportAsync(grunnlag, ct);
                    var rapport = await laster.LastAsync(id, res.Dokument, "ki", ki.Oppdagelseskilde, bruker.Navn, ct);
                    return Results.Ok(rapport with { KiInputTokens = res.InputTokens, KiOutputTokens = res.OutputTokens, KiKastedeRader = res.Kastet.Count });
                }
                default:
                    return Results.BadRequest(new { feil = $"Ukjent lag '{lag}'. Gyldige verdier: monster, ki." });
            }
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("LastStrukturforslag")
    .WithSummary("Issue #313 — kjører strukturkonverteringen (?lag=monster [standard] | ki) på rettskildens gjeldende noder og laster " +
        "utsagnene som forslag (status maskinelt_foreslatt, oppdagelseskilde monster:<id> | ki:<modell>). Aktører løses bare ved eksakt " +
        "treff; ellers navnekandidat. Svarer med tall per kategori, utfall per utsagn og årsakene til det som ikke ble lastet.");

// [Ny, issue #378 A1, Johanns godkjenning 2026-10-15] Aktørsveipet — steg 1 før forslagene. Samme konvertering som /strukturforslag, men
// bare aktørene klassifiseres (kjent | ny_navneform_for_kjent_aktor | ny_aktor | generisk | flertydig). Skriver ALDRI forslag.
// ?navnekandidater=true legger aktørene som ikke er kjent i navnekandidatkøen (gjennomgang i veiviseren); uten er det en ren tørrkjøring.
rettskilder.MapPost("/{id:guid}/aktorsveip", async (Guid id, string? lag, bool? navnekandidater, HttpRequest request, RegelIdeDbContext db,
        RegelIde.Data.Strukturkonvertering.StrukturforslagTjeneste laster, IServiceProvider tjenester, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var grunnlag = await laster.ByggGrunnlagAsync(id, ct);
            RegelIde.Data.Strukturkonvertering.Strukturdokument dok;
            switch (lag ?? "monster")
            {
                case "monster":
                    dok = new RegelIde.Data.Strukturkonvertering.MonsterStrukturkonverterer().Konverter(grunnlag);
                    break;
                case "ki":
                    dok = (await tjenester.GetRequiredService<RegelIde.Data.Strukturkonvertering.KiStrukturkonverterer>()
                        .KonverterMedRapportAsync(grunnlag, ct)).Dokument;
                    break;
                default:
                    return Results.BadRequest(new { feil = $"Ukjent lag '{lag}'. Gyldige verdier: monster, ki." });
            }
            return Results.Ok(await laster.AktorsveipAsync(id, dok, lag ?? "monster", navnekandidater ?? false, bruker.Navn, ct));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("Aktorsveip")
    .WithSummary("Issue #378 A1 — aktørsveip: alle tekstformer på aktørplass i konverteringen (?lag=monster|ki) med status kjent | " +
        "ny_navneform_for_kjent_aktor | ny_aktor | generisk | flertydig. Skriver ingen forslag. ?navnekandidater=true legger aktørene som " +
        "ikke er kjent (unntatt flertydige) i navnekandidatkøen.");

// [Ny, issue #387, Johanns go 2026-10-27] Fasiten inn i appen: utsagnene i data/fasit/strukturmodell lastes som FAGLIG VURDERT (opphav
// fasit:<fil>:<id>) gjennom forslagskøens tjenestevei (StrukturforslagTjeneste → StrukturkantTjeneste). Kan kjøres flere ganger: lik rad =
// uendret, endret rad = revisjon, avvist = respektert, godkjent/faglig vurdert fra annen kilde = aldri overskrevet (konflikt listes).
// ?torrkjoring=true skriver ingenting. ?fil= kan gjentas; uten fil kjøres alle fem. Mappen er RegelIde:Fasitmappe (samme mønster som
// RegelIde:Kildemappe: containeren har ikke repoets mappestruktur).
// [Ny, barnehagedemoen PR 3] Tjenestelista for en lov (data/fasit/tjenester/<fil>) som mastertjenester, faglig vurdert. Tørrkjøring er
// standard: ?torrkjoring=false skriver. Idempotent; aktører opprettes aldri her (det som mangler, står som hull i rapporten).
app.MapPost("/api/fasit/tjenester/import", async (string? fil, bool? torrkjoring, HttpRequest request, RegelIdeDbContext db,
        TjenestefasitImport import, IConfiguration konfig, IWebHostEnvironment miljo, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var filnavn = string.IsNullOrWhiteSpace(fil) ? "barnehageloven.json" : Path.GetFileName(fil);
        var mappe = konfig["RegelIde:Tjenestefasitmappe"]
            ?? Path.GetFullPath(Path.Combine(miljo.ContentRootPath, "..", "..", "data", "fasit", TjenestefasitImport.Mappe));
        var sti = Path.Combine(mappe, filnavn);
        if (!File.Exists(sti)) return Results.NotFound(new { feil = $"Fant ikke {sti}." });
        var rapport = await import.ImporterAsync(filnavn, TjenestefasitImport.Les(sti), torrkjoring ?? true, bruker.Navn, ct);
        return Results.Ok(rapport);
    })
    .WithName("ImporterTjenestefasit")
    .WithSummary("Barnehagedemoen PR 3 — importerer tjenestelista for en lov som mastertjenester (faglig vurdert, aldri godkjent), med " +
        "hjemler og premisser. Tørrkjøring er standard. Det som ikke finnes (node, aktør, kant), blir hull i rapporten.");

// [Ny, barnehagedemoen PR 3b] Forslag om at kommunenes skjema hører til mastertjenestene, fra reglene i
// data/fasit/tjenester/<lov>-skjemaregler.json. Tørrkjøring er standard. Tvetydige skjema får ikke forslag.
app.MapPost("/api/fasit/tjenester/skjemakobling", async (string? fil, bool? torrkjoring, HttpRequest request, RegelIdeDbContext db,
        SkjemakoblingTjeneste kobling, IConfiguration konfig, IWebHostEnvironment miljo, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var filnavn = string.IsNullOrWhiteSpace(fil) ? "barnehageloven-skjemaregler.json" : Path.GetFileName(fil);
        var mappe = konfig["RegelIde:Tjenestefasitmappe"]
            ?? Path.GetFullPath(Path.Combine(miljo.ContentRootPath, "..", "..", "data", "fasit", TjenestefasitImport.Mappe));
        var sti = Path.Combine(mappe, filnavn);
        if (!File.Exists(sti)) return Results.NotFound(new { feil = $"Fant ikke {sti}." });
        return Results.Ok(await kobling.KjorAsync(Skjemaregler.Les(sti), torrkjoring ?? true, bruker.Navn, ct));
    })
    .WithName("KjorSkjemakobling")
    .WithSummary("Barnehagedemoen PR 3b — foreslår koblinger fra kommunenes skjema til mastertjenestene etter reglene. Tørrkjøring er standard.");

// [Ny, pilot sykt barn, prosjekteierens avgjørelse 2026-12-11] Den åpne tjenestekatalogen (docs/38 §5): CPSV-AP-NO 1.2 som JSON-LD, én fil
// per tjeneste fra fasitfila og catalog.jsonld. Leser bare basen. Uten ?skriv=true returneres filene; med skriv=true skrives de til
// RegelIde:Katalogmappe (standard: nettside/katalog/tjenester i repoet), som publiseres på GitHub Pages når PR-en er flettet. Skrivingen
// rører filer, ikke basen, og kjøres bare når den kalles (ingen oppstartsjobb, CLAUDE.md §4).
app.MapPost("/api/katalog/apen/eksport", async (string? fil, string? versjon, DateOnly? dato, string? basisUrl, bool? skriv, HttpRequest request,
        RegelIdeDbContext db, ApenTjenestekatalogTjeneste katalog, IConfiguration konfig, IWebHostEnvironment miljo, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var filnavn = string.IsNullOrWhiteSpace(fil) ? "sykt-barn.json" : Path.GetFileName(fil);
        var mappe = konfig["RegelIde:Tjenestefasitmappe"]
            ?? Path.GetFullPath(Path.Combine(miljo.ContentRootPath, "..", "..", "data", "fasit", TjenestefasitImport.Mappe));
        var sti = Path.Combine(mappe, filnavn);
        if (!File.Exists(sti)) return Results.NotFound(new { feil = $"Fant ikke {sti}." });
        var fasit = TjenestefasitImport.Les(sti);
        if (fasit.Katalog is null) return Results.BadRequest(new { feil = $"{filnavn} har ingen «katalog»-blokk." });
        var valg = new KatalogValg(versjon ?? "1.0.0", dato ?? DateOnly.FromDateTime(DateTime.UtcNow), basisUrl ?? KatalogValg.StandardBasisUrl);
        var tjenester = await katalog.HentAsync(filnavn, fasit, ct);
        var presisjon = Presisjonsregister.Standard.SlaOpp(Presisjonsfelt.Tjeneste, $"fasit:{TjenestefasitImport.Mappe}/{filnavn}:");
        var filer = ApenTjenestekatalogJsonLd.Bygg(fasit, tjenester, valg, presisjon);
        // [Ny, #566] HTML-sidene for livshendelsene og klassene, så IRI-ene deres svarer på Pages.
        var sider = ApenTjenestekatalogJsonLd.Sider(fasit, tjenester, valg);
        if (skriv != true)
        {
            return Results.Ok(new { valg, tjenester = tjenester.Count, filer = filer.ToDictionary(f => f.Key, f => (object)f.Value), sider = sider.Keys });
        }
        var utmappe = konfig["RegelIde:Katalogmappe"]
            ?? Path.GetFullPath(Path.Combine(miljo.ContentRootPath, "..", "..", "nettside", "katalog", "tjenester"));
        Directory.CreateDirectory(utmappe);
        var utf8 = new System.Text.UTF8Encoding(false);
        foreach (var (navn, innhold) in filer)
        {
            await File.WriteAllTextAsync(Path.Combine(utmappe, navn), ApenTjenestekatalogJsonLd.Serialiser(innhold), utf8, ct);
        }
        foreach (var (sidesti, html) in sider)
        {
            var full = Path.Combine(utmappe, sidesti.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            await File.WriteAllTextAsync(full, html, utf8, ct);
        }
        return Results.Ok(new { valg, tjenester = tjenester.Count, skrevet = filer.Keys.Concat(sider.Keys), mappe = utmappe });
    })
    .WithName("EksporterApenTjenestekatalog")
    .WithSummary("Pilot sykt barn — den åpne katalogen (CPSV-AP-NO 1.2 JSON-LD, DCAT-katalog, samlet fil og HTML-sider for livshendelser og klasser) for tjenestene i en fasitfil. ?skriv=true skriver filene.");

// [Ny, pilot sykt barn, prosjekteierens avgjørelse 2026-12-11, docs/38 §11] Klassene «regionalt helseforetak» og «helseforetak» med medlemmer fra
// Enhetsregisteret og organiseringen fra Forvaltningsdatabasen. Tørrkjøring er standard; ?skriv=true skriver. Idempotent. Ingen nettverkskall
// (lista er innebygd), og kjøres bare når den kalles.
app.MapPost("/api/klasser/helseforetak", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, HelseforetakKlasserTjeneste tjeneste,
        CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try { return Results.Ok(await tjeneste.KjorAsync(skriv == true, bruker.Navn, ct: ct)); }
        catch (InvalidOperationException ex) { return Results.Conflict(new { feil = ex.Message }); }
    })
    .WithName("KjorHelseforetakKlasser")
    .WithSummary("Pilot sykt barn — klassene regionalt helseforetak og helseforetak med M medlem_av og organiseringen fra Forvaltningsdatabasen. Tørrkjøring er standard.");

app.MapGet("/api/tjenester-masterforslag", async (Guid? master, Guid? virksomhet, string? status, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var rader = await db.HandlingMasterforslag
            .Where(f => (master == null || f.MasterTjenesteId == master) && (status == null || f.Status == status))
            .Join(db.Handlinger, f => f.HandlingId, h => h.Id, (f, h) => new { f, h })
            .Join(db.Tjenester, x => x.h.TjenesteId, t => t.Id, (x, t) => new { x.f, x.h, t.VirksomhetId })
            .Where(x => virksomhet == null || x.VirksomhetId == virksomhet)
            .Join(db.Tjenester, x => x.f.MasterTjenesteId, m => m.Id, (x, m) => new
            {
                x.f.Id, x.f.HandlingId, Handling = x.h.Navn, x.VirksomhetId, x.f.MasterTjenesteId, Master = m.Tittel, x.f.Regel, x.f.Grunnlag, x.f.Status,
            })
            .OrderBy(x => x.Master).ThenBy(x => x.Handling).ToListAsync(ct);
        return Results.Ok(rader);
    })
    .WithName("HentMasterforslag")
    .WithSummary("Barnehagedemoen PR 3b — forslagene om skjema → mastertjeneste, filtrert på master, virksomhet og status.");

app.MapPost("/api/tjenester-masterforslag/{id:guid}/{handling}", async (Guid id, string handling, HttpRequest request, RegelIdeDbContext db,
        SkjemakoblingTjeneste kobling, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var f = handling switch
            {
                "godkjenn" => await kobling.GodkjennAsync(id, bruker.Navn, ct),
                "avvis" => await kobling.AvvisAsync(id, bruker.Navn, ct),
                _ => throw new ArgumentException($"Ukjent handling «{handling}». Gyldige: godkjenn, avvis."),
            };
            return f is null ? Results.NotFound(new { feil = $"Ingen forslag med id '{id}'." }) : Results.Ok(new { f.Id, f.Status });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("BehandleMasterforslag")
    .WithSummary("Barnehagedemoen PR 3b — godkjenn (knytter skjemaet til kommunens instans av masteren) eller avvis et forslag.");

// [Ny, barnehagedemoen PR 6] Et kommunalt reglement fra data/kilder/raw-kommunal (<navn>.json + HTML-fila den peker på) som virksomhetseid
// rettskilde av typen Reglement. Tørrkjøring er standard.
app.MapPost("/api/kilder/kommunalt-reglement/import", async (string fil, bool? torrkjoring, HttpRequest request, RegelIdeDbContext db,
        KommunaltReglementImport import, IConfiguration konfig, IWebHostEnvironment miljo, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var mappe = konfig["RegelIde:KommunalKildemappe"]
            ?? Path.GetFullPath(Path.Combine(miljo.ContentRootPath, "..", "..", "data", "kilder", "raw-kommunal"));
        var sti = Path.Combine(mappe, Path.GetFileName(fil));
        if (!File.Exists(sti)) return Results.NotFound(new { feil = $"Fant ikke {sti}." });
        var kilde = KommunaltReglementKilde.Les(sti);
        var html = Path.Combine(mappe, Path.GetFileName(kilde.Fil));
        if (!File.Exists(html)) return Results.NotFound(new { feil = $"Fant ikke {html}." });
        return Results.Ok(await import.ImporterAsync(kilde, await File.ReadAllTextAsync(html, ct), torrkjoring ?? true, bruker.Navn, ct));
    })
    .WithName("ImporterKommunaltReglement")
    .WithSummary("Barnehagedemoen PR 6 — et kommunalt reglement (HTML) som virksomhetseid rettskilde av typen Reglement: paragraf, ledd og punkt, " +
        "AKN og rå-HTML. Tørrkjøring er standard.");

// [Ny, korpushull-runden 2026-12-25, docs/42 §9] Et statlig dokument som ikke er kunngjort i Lovdata (først rundskriv T-3/12), fra tekstlaget i
// data/kilder/raw-statlig/<fil> med sidefila ved siden av. Ingen nettverkskall: fila er hentet på forhånd (README.md der). Tørrkjøring er standard.
app.MapPost("/api/kilder/statlig-dokument/import", async (string fil, bool? torrkjoring, HttpRequest request, RegelIdeDbContext db,
        StatligDokumentImport import, IConfiguration konfig, IWebHostEnvironment miljo, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var mappe = konfig["RegelIde:StatligKildemappe"]
            ?? Path.GetFullPath(Path.Combine(miljo.ContentRootPath, "..", "..", "data", "kilder", "raw-statlig"));
        var sti = Path.Combine(mappe, Path.GetFileName(fil));
        if (!File.Exists(sti)) return Results.NotFound(new { feil = $"Fant ikke {sti}." });
        var kilde = StatligDokumentKilde.Les(sti);
        var tekst = Path.Combine(mappe, Path.GetFileName(kilde.Fil));
        if (!File.Exists(tekst)) return Results.NotFound(new { feil = $"Fant ikke {tekst}." });
        return Results.Ok(await import.ImporterAsync(kilde, await File.ReadAllTextAsync(tekst, ct), torrkjoring ?? true, bruker.Navn, ct));
    })
    .WithName("ImporterStatligDokument")
    .WithSummary("Korpushull-runden (docs/42 §9) — et statlig dokument uten ELI (rundskriv, delegeringsbrev) fra tekstlaget i data/kilder/raw-statlig, " +
        "med identifikatoren i eli-feltet og utstederen som eier. Tørrkjøring er standard.");

// [Ny, barnehagedemoen PR 6] Et kommunalt organ og utsagnene om det (data/fasit/kommunal/<fil>), faglig vurdert. Tørrkjøring er standard.
app.MapPost("/api/fasit/kommunal/import", async (string fil, bool? torrkjoring, HttpRequest request, RegelIdeDbContext db,
        KommunaltOrganImport import, IConfiguration konfig, IWebHostEnvironment miljo, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var mappe = konfig["RegelIde:KommunalFasitmappe"]
            ?? Path.GetFullPath(Path.Combine(miljo.ContentRootPath, "..", "..", "data", "fasit", KommunaltOrganImport.Mappe));
        var sti = Path.Combine(mappe, Path.GetFileName(fil));
        if (!File.Exists(sti)) return Results.NotFound(new { feil = $"Fant ikke {sti}." });
        var r = await import.ImporterAsync(Path.GetFileName(fil), KommunaltOrganFil.Les(sti), torrkjoring ?? true, bruker.Navn, ct);
        return Results.Ok(new { r.Organ, r.Torrkjoring, r.OrganUtfall, utsagn = r.Utsagn.Select(u => new { id = u.Id, utfall = u.Utfall }), r.Hull });
    })
    .WithName("ImporterKommunaltOrgan")
    .WithSummary("Barnehagedemoen PR 6 — et kommunalt organ og utsagnene om det fra et reglement (faglig vurdert). Tørrkjøring er standard.");

// [Ny, sameloven kap. 3, 2026-12-23] En kantfil (data/fasit/strukturmodell/<fil>/kanter.json): strukturkanter med hjemmel på leddnivå og sitat,
// skrevet som forslag med oppdagelseskilden fasit:<fil>:<kant>. Tørrkjøring er standard; ?skriv=true skriver. Idempotent. Kjøres bare når den kalles.
app.MapPost("/api/fasit/kantfil/import", async (string fil, bool? skriv, HttpRequest request, RegelIdeDbContext db, KantfilImportTjeneste tjeneste,
        IConfiguration konfig, IWebHostEnvironment miljo, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var mappe = konfig["RegelIde:Fasitmappe"]
            ?? Path.GetFullPath(Path.Combine(miljo.ContentRootPath, "..", "..", "data", "fasit", "strukturmodell"));
        var sti = KantfilImportTjeneste.Sti(mappe, fil);
        if (sti is null) return Results.BadRequest(new { feil = $"«{fil}» er ikke et gyldig kantfilnavn." });
        if (!File.Exists(sti)) return Results.NotFound(new { feil = $"Fant ikke {sti}." });
        try { return Results.Ok(await tjeneste.KjorAsync(sti, skriv == true, bruker.Navn, ct)); }
        catch (InvalidOperationException ex) { return Results.Conflict(new { feil = ex.Message }); }
    })
    .WithName("ImporterKantfil")
    .WithSummary("En kantfil med strukturkanter (for eksempel sameloven-kap3) som forslag. Tørrkjøring er standard; ?skriv=true skriver.");

app.MapPost("/api/fasit/strukturmodell/import", async (string[]? fil, bool? torrkjoring, bool? navnekandidater, HttpRequest request,
        RegelIdeDbContext db, RegelIde.Data.Strukturkonvertering.StrukturforslagTjeneste laster, IConfiguration konfig, IWebHostEnvironment miljo,
        CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var mappe = konfig["RegelIde:Fasitmappe"]
            ?? Path.GetFullPath(Path.Combine(miljo.ContentRootPath, "..", "..", "data", "fasit", "strukturmodell"));
        var filer = fil is { Length: > 0 } ? fil : RegelIde.Data.Strukturkonvertering.Fasitfil.Filer;
        try
        {
            var lest = filer.Select(f => RegelIde.Data.Strukturkonvertering.Fasitfil.Les(mappe, f)).ToList();
            var rapporter = new List<RegelIde.Data.Strukturkonvertering.FasitimportRapport>();
            foreach (var f in lest)
            {
                rapporter.Add(await laster.ImporterFasitAsync(f, torrkjoring ?? false, navnekandidater ?? false, bruker.Navn, ct));
            }
            return Results.Ok(RegelIde.Data.Strukturkonvertering.StrukturforslagTjeneste.SlaSammen(torrkjoring ?? false, rapporter));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("ImporterFasit")
    .WithSummary("Issue #387 — laster fasiten (data/fasit/strukturmodell) som faglig vurdert, opphav fasit:<fil>:<id>. ?fil= (gjentas; uten = " +
        "alle fem), ?torrkjoring=true (skriver ingenting), ?navnekandidater=true (aktører som ikke kan løses opp, legges i navnekandidatkøen). " +
        "Svarer med tall per fil og utfall, årsakene til det som ikke ble lastet, uløste aktører og konfliktene.");

// [Ny, docs/39 §5] Klikket på en tagg: hva den peker på, kilden, eieren og (for et aktørnavn) hvem som har ansvaret nå, med etterfølgeren når
// aktøren er utgått. Samme tagger som GET /tagger (samme synlighet).
rettskilder.MapGet("/{id:guid}/tagger/oppslag", async (Guid id, HttpRequest request, RettskildeRepository repo, TaggOppslagTjeneste oppslag,
        RegelIdeDbContext db, CancellationToken ct) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen rettskilde med id '{id}'." });
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        return Results.Ok(await oppslag.OppslagAsync(id, bruker.VirksomhetId, ct));
    })
    .WithOpenApi()
    .WithName("HentTaggoppslag")
    .WithSummary("Docs/39 §5 — per tagg: referansen (begrep med kategori, eller navneform og aktør), kilden, eieren, og aktøren som har ansvaret nå " +
        "(etterfølgeren når aktøren er utgått; alle når kjeden deler seg; «etterfølger ukjent» når ingen tok over).");

// [Ny, issue #378 B6] Taggen bruker bindingen: for hver virksomhet-tagg i rettskilden som peker på en GENERISK navneform, hva den betyr der.
rettskilder.MapGet("/{id:guid}/generiske-tagger", async (Guid id, GeneriskNavneformTjeneste generiske, CancellationToken ct) =>
        Results.Ok(await generiske.LosOppTaggerAsync(id, ct)))
    .WithOpenApi()
    .WithName("HentGeneriskeTaggerIRettskilde")
    .WithSummary("Issue #378 B6 — oppløsningen av tagger mot generiske navneformer i rettskilden: bundet (med referent), ubundet eller flertydig.");

rettskilder.MapGet("/{id:guid}/referert-av-tjenester", async (Guid id, RettskildeRepository repo) =>
        Results.Ok(await repo.ReferertAvTjenesterAsync(id)))
    .WithName("HentRettskildeReferertAvTjenester")
    .WithSummary("Byggesteg 4 — hvilke tjenester som refererer denne rettskilden (motsatt retning av tjenestens regelverksreferanser).");

rettskilder.MapGet("/{id:guid}/referert-av-dokumenter", async (Guid id, RettskildeRepository repo) =>
        Results.Ok(await repo.ReferertAvAndreDokumenterAsync(id)))
    .WithName("HentRettskildeReferertAvDokumenter")
    .WithSummary("Punkt 6/9 — hvilke ANDRE dokumenters (håndbok/rundskriv) noder som refererer denne rettskilden.");

rettskilder.MapGet("/{id:guid}/statistikk", async (Guid id, RettskildeRepository repo, CancellationToken ct) =>
    {
        var statistikk = await repo.StatistikkAsync(id, ct);
        return statistikk is null ? Results.NotFound(new { feil = $"Ingen rettskilde med id '{id}'." }) : Results.Ok(statistikk);
    })
    .WithName("HentRettskildeStatistikk")
    .WithSummary("[Ny, issue #286] «Denne loven forvaltes av X virksomheter, har Y begrep, har Z tjenester». " +
        "Presis telledefinisjon (se RettskildeRepository.StatistikkAsync sin doc-kommentar for full begrunnelse): " +
        "AntallTjenester = distinkte Tjeneste-rader med >=1 TjenesteRegelverksreferanse til DENNE rettskilden. " +
        "AntallBegrep = distinkte Begrep-rader tagget (TekstTagger.Kind='begrep') i denne rettskildens løpetekst. " +
        "AntallVirksomheter = union av: virksomheter hvis navneform er tagget (Kind='virksomhet') i teksten, PLUSS " +
        "virksomheter i BEGGE ender av en strukturkant med HjemmelRettskildeId==denne (issue #311; før: " +
        "myndighetstildelinger og virksomhetsrelasjoner). Åpen lesing, samme holdning som resten av GET /api/rettskilder/{id}/*.");

// ---------- Punkt 8 (avklaringsrunde 2026-08-13) — §3.4s multi-sti og §3.2s lenker for en   ----------
// ---------- Brukerveiledning. Tomme lister for enhver annen doctype, ikke en feil.          ----------

rettskilder.MapGet("/{id:guid}/stier", async (Guid id, RettskildeRepository repo) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen rettskilde med id '{id}'." });
        var stier = await repo.StierForAsync(id);
        return Results.Ok(stier.Select(NettsideStiDto.FraEntitet));
    })
    .WithName("HentRettskildeStier")
    .WithSummary("§3.4 — navigasjonsstiene en Brukerveiledning opptrer under. Tom liste for andre doctyper.");

rettskilder.MapGet("/{id:guid}/nettside-lenker", async (Guid id, RettskildeRepository repo) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen rettskilde med id '{id}'." });
        return Results.Ok(await repo.NettsideLenkerForAsync(id));
    })
    .WithName("HentRettskildeNettsideLenker")
    .WithSummary("§3.2 — utgående lenker (lenker_til/lovdatalenke) fra en Brukerveilednings side-node, med oppløsningsstatus.");

// ---------- Referanser (2026-07-30) — generell variant av håndbokens lovreferanse-kobling,     ----------
// ---------- brukbar på en node i HVILKEN SOM HELST rettskilde, ikke bare håndbok-kommentarer.  ----------

rettskilder.MapPost("/{rettskildeId:guid}/noder/{nodeId:guid}/referanser", async (Guid rettskildeId, Guid nodeId, KobleLovreferanseRequest body,
        HandbokForfatterTjeneste tjeneste, RettskildeRepository repo, CancellationToken ct) =>
    {
        if (await repo.FinnAsync(rettskildeId) is null) return Results.NotFound(new { feil = $"Ingen rettskilde med id '{rettskildeId}'." });
        try
        {
            var referanse = await tjeneste.KobleLovreferanseAsync(nodeId, body.TilRettskildeId, body.TilEid, ct);
            return Results.Created($"/api/rettskilder/{rettskildeId}/referanser", RettskildeReferanseDto.FraEntitet(referanse));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KobleRettskildeNodeReferanse")
    .WithSummary("Kobler en manuell referanse fra en node til en eId — samme mekanisme som håndbokens lovreferanser, men uten håndbok-binding.");

rettskilder.MapDelete("/{rettskildeId:guid}/referanser/{referanseId:guid}", async (Guid rettskildeId, Guid referanseId,
        HandbokForfatterTjeneste tjeneste, CancellationToken ct) =>
    {
        try
        {
            return await tjeneste.FjernLovreferanseAsync(referanseId, ct)
                ? Results.NoContent()
                : Results.NotFound(new { feil = $"Ingen referanse med id '{referanseId}'." });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("FjernRettskildeNodeReferanse")
    .WithSummary("Fjerner en manuelt lagt referanse. Kilde-referanser (Opprinnelse='import') kan ikke fjernes her.");

// ---------- Tekst-tagging (2026-07-24, AK-3.3.1–3.3.4) — krever X-Bruker-Id, tagger er alltid ----------
// ---------- virksomhetens eget arbeidsprodukt (§0.1 i domenemodellen), aldri delt på tvers.     ----------

rettskilder.MapGet("/{id:guid}/tagger", async (Guid id, HttpRequest request, RettskildeRepository repo,
        TekstTaggTjeneste taggTjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen rettskilde med id '{id}'." });

        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }

        var egneTagger = await taggTjeneste.ListerForAsync(id, bruker.VirksomhetId, ct);
        return Results.Ok(egneTagger.Select(TekstTaggDto.FraEntitet));
    })
    .WithName("HentTekstTagger")
    .WithSummary("Lister taggene brukeren ser i rettskilden: egne, ansvarlig departements, aktørlaget og alle tagger fra en delt prosess " +
        "(kilde fasit, mønster, KI eller forekomst; docs/39 §3.3). Manuelle vilkår-, tjeneste- og regeltagger er virksomhetens egne.");

rettskilder.MapPost("/{id:guid}/tagger", async (Guid id, HttpRequest request, OpprettTekstTaggRequest body,
        RettskildeRepository repo, TekstTaggTjeneste taggTjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen rettskilde med id '{id}'." });

        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }

        TekstTaggEntitet? opprettet;
        try
        {
            opprettet = await taggTjeneste.OpprettAsync(id, bruker.VirksomhetId, bruker.Navn, body.NodeEid,
                body.StartOffset, body.EndOffset, body.QuotePrefix, body.QuoteExact, body.QuoteSuffix, body.Kind, ct, TaggKilder.Manuell);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }

        if (opprettet is null)
        {
            return Results.NotFound(new { feil = $"Ingen node med eId '{body.NodeEid}' i rettskilde '{id}'." });
        }

        return Results.Created($"/api/rettskilder/{id}/tagger/{opprettet.Id}", TekstTaggDto.FraEntitet(opprettet));
    })
    .WithName("OpprettTekstTagg")
    .WithSummary("Oppretter en ny tekst-tag (AK-3.3.1–3.3.2). ref_id er alltid null i byggesteg 1 (se docs/06-veikart.md).");

rettskilder.MapDelete("/{id:guid}/tagger/{taggId:guid}", async (Guid id, Guid taggId, HttpRequest request,
        TekstTaggTjeneste taggTjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }

        var resultat = await taggTjeneste.SlettAsync(id, taggId, bruker.VirksomhetId, bruker.Navn, ct);
        return resultat switch
        {
            SlettResultat.Ok => Results.NoContent(),
            SlettResultat.IkkeFunnet => Results.NotFound(new { feil = $"Ingen tagg med id '{taggId}' på rettskilde '{id}'." }),
            SlettResultat.TilhorerAnnenVirksomhet => Results.Json(new { feil = "Taggen tilhører en annen virksomhet." }, statusCode: 403),
            SlettResultat.HarPublisertReferanse => Results.Conflict(new { feil = "Taggen har en publisert referanse og kan ikke fjernes (AK-3.3.4)." }),
            _ => throw new InvalidOperationException($"Ukjent SlettResultat '{resultat}'."),
        };
    })
    .WithName("SlettTekstTagg")
    .WithSummary("Fjerner (arkiverer) en egendefinert tagg — AK-3.3.4.");

rettskilder.MapPost("/{id:guid}/tagger/{taggId:guid}/koble", async (Guid taggId, HttpRequest request, KobleTaggTilEntitetRequest body,
        TekstTaggTjeneste taggTjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var oppdatert = await taggTjeneste.KobleTilEntitetAsync(taggId, body.RefId, bruker.Navn, ct);
            return oppdatert is null
                ? Results.NotFound(new { feil = $"Ingen tagg med id '{taggId}'." })
                : Results.Ok(TekstTaggDto.FraEntitet(oppdatert));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KobleTekstTaggTilEntitet")
    .WithSummary("Kobler en eksisterende tagg til en Begrep/Tjeneste-rad (byggesteg 2) — låser opp TekstTaggEntitet.RefId.");

// ---------- Import (2026-07-24) — krever X-Bruker-Id for attribusjon, se GjeldendeBrukerTjeneste ----------

rettskilder.MapPost("/fil", async (HttpRequest request, IFormFile fil, Guid? virksomhetId,
        RettskildeImportTjeneste importer, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }

        using var leser = new StreamReader(fil.OpenReadStream(), System.Text.Encoding.UTF8);
        var html = await leser.ReadToEndAsync(ct);

        KonverteringResultat resultat;
        try
        {
            resultat = LovdataKonverterer.Konverter(html);
        }
        catch (Exception ex) when (ex is FormatException or NotSupportedException)
        {
            // §3.3: importen skal feile tydelig, ikke gjette — inkl. filer i et format parseren ikke
            // kjenner igjen (f.eks. Lovdatas nettside-HTML for lokale forskrifter, se src/README.md).
            return Results.BadRequest(new { feil = $"Kunne ikke tolke filen som Lovdata-HTML: {ex.Message}" });
        }

        var rettskildeId = await importer.ImporterAsync(resultat, virksomhetId, bruker.Navn, ct);
        return Results.Created($"/api/rettskilder/{rettskildeId}", new { id = rettskildeId });
    })
    .DisableAntiforgery()
    .WithName("ImporterFraFil")
    .WithSummary("Importerer en rettskilde fra en opplastet HTML-fil (Lovdatas \"XML-kompatible HTML\"-format). " +
        "?virksomhetId angir at dette er virksomhetens egen lokale kilde; utelatt = delt/nasjonal kilde.");

rettskilder.MapPost("/lovdata", async (HttpRequest request, LovdataImportRequest body,
        LovdataBulkHenter henter, RettskildeImportTjeneste importer, LovdataImportstatusTjeneste importstatusTjeneste,
        RegelIdeDbContext db, ILogger<Program> logger, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }

        string html;
        try
        {
            html = await henter.HentRaaHtmlAsync(body.Datokode, ct);
        }
        catch (Exception ex) when (ex is FormatException or InvalidOperationException)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }

        // Avledet fra datokoden ALENE (samme som LovdataFullimportTjeneste) — alltid tilgjengelig her,
        // siden HentRaaHtmlAsync over allerede har bekreftet at datokoden er velformet.
        var eli = LovdataIdentifikatorer.AvledEliFraDatokode(body.Datokode, out var kildetype);
        var type = kildetype == Kildetype.Lov ? "lov" : "forskrift";
        var tittel = LovdataBulkHenter.LesTittelBesteForsok(html);

        KonverteringResultat resultat;
        try
        {
            resultat = LovdataKonverterer.Konverter(html);
        }
        catch (Exception ex) when (ex is FormatException or NotSupportedException)
        {
            // Konsistens (2026-08-20, se LovdataImportstatusTjeneste): brukeren kan ha trigget denne
            // enkeltimporten nettopp FORDI dokumentet stod som importert=false i lovdata_importstatus
            // (fra forrige fullimport-runde) — hvis det fortsatt feiler, skal raden få den FERSKE
            // feilmeldingen, ikke stå igjen med en utdatert én til neste app-restart. Svelger egne feil
            // her: denne bekvemmeligheten skal aldri velte feilresponsen brukeren allerede skal få.
            try
            {
                await importstatusTjeneste.OppdaterAsync(body.Datokode, type, tittel, eli, importert: false, rettskildeId: null, ex.Message, ct);
            }
            catch (Exception statusEx) when (statusEx is not OperationCanceledException)
            {
                logger.LogWarning(statusEx, "Kunne ikke oppdatere lovdata_importstatus for {Datokode} etter mislykket enkeltimport.", body.Datokode);
            }

            return Results.UnprocessableEntity(new { feil = $"Hentet fra Lovdata, men kunne ikke tolke innholdet: {ex.Message}" });
        }

        // Alltid delt/nasjonalt (virksomhetId=null) -- dette endepunktet henter kun fra Lovdatas
        // offisielle bulk-datasett, som per definisjon kun inneholder nasjonale Lov/Forskrift.
        var rettskildeId = await importer.ImporterAsync(resultat, virksomhetId: null, bruker.Navn, ct);

        // Konsistens (2026-08-20, se LovdataImportstatusTjeneste): en vellykket enkeltimport her skal
        // ALLTID gjenspeiles i lovdata_importstatus også, ikke bare fullimport-rundens egen skriving —
        // ellers står raden fortsatt som importert=false med en utdatert feilmelding selv om dokumentet
        // nå faktisk er en ekte rettskilde.
        await importstatusTjeneste.OppdaterAsync(body.Datokode, type, tittel, eli, importert: true, rettskildeId, feilmelding: null, ct);

        return Results.Created($"/api/rettskilder/{rettskildeId}", new { id = rettskildeId });
    })
    .WithName("ImporterFraLovdata")
    .WithSummary("Henter og importerer en rettskilde fra Lovdatas offisielle bulk-datasett via datokode " +
        "(f.eks. \"LOV-1989-06-02-27\"). Alltid en delt/nasjonal kilde. Oppdaterer også lovdata_importstatus " +
        "for denne datokoden (konsistens med LovdataFullimportTjeneste).");

app.MapGet("/api/lovdata-katalog/sok", async (string q, LovdataKatalogTjeneste tjeneste, CancellationToken ct) =>
    {
        var treff = await tjeneste.SokAsync(q, ct);
        return Results.Ok(treff.Select(LovdataKatalogTreffDto.FraEntitet));
    })
    .WithOpenApi()
    .WithName("SokLovdataKatalog")
    .WithSummary("Søker i en lokal, søkbar katalog over Lovdatas bulk-datasett (byggesteg 5 runde 2) — " +
        "kun metadata, bygges/fornyes automatisk (24t foreldelsesgrense). Bruk treffets datokode mot " +
        "/api/rettskilder/lovdata for selve importen.");

app.MapGet("/api/lovdata-importstatus", async (bool? importert, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var sporsmal = db.LovdataImportstatuser.AsQueryable();
        if (importert is { } i) sporsmal = sporsmal.Where(s => s.Importert == i);

        var treff = await sporsmal.OrderBy(s => s.Datokode).ToListAsync(ct);
        return Results.Ok(treff.Select(LovdataImportstatusDto.FraEntitet));
    })
    .WithName("HentLovdataImportstatus")
    .WithSummary("Siste kjente importforsøk per KJENT Lovdata-dokument (fra bulk-arkivet), skrevet av " +
        "LovdataFullimportTjeneste — inkl. dokumenter som IKKE lot seg AKN-importere (importert=false), " +
        "med tittel/ELI/feilmelding til triage. ?importert=false viser kun det som trengs å prioriteres.");

// ---------- Administrasjon-Lovdata-resynk (GitHub-issue #104): manuell trigger, database-lagret ----------
// ---------- frekvensstyring, og synlig kjøre-historikk for LovdataFullimportTjeneste.               ----------

// [Ny, hjemmel-presisjon-runden, 2026-09-10, issue #217] Engangs-/gjentakbar etterfylling: peker
// eksisterende hjemmelrader på den noden kilden faktisk presiserer («§ 13-1 fjerde ledd» →
// …/§13-1/ledd-4). Idempotent, og verdt å kjøre på nytt etter at flere lover er importert — en
// presisering som ikke kunne løses fordi loven manglet, løses da.
app.MapPost("/api/administrasjon/hjemmel-presisjon-etterfylling",
        async (HjemmelPresisjonEtterfyllingTjeneste tjeneste, CancellationToken ct) =>
            Results.Ok(await tjeneste.KjorAsync(ct)))
    .WithName("EtterfyllHjemmelPresisjon")
    .WithSummary("Oppgraderer hjemmelrader fra paragraf- til ledd-nivå ved å reparse den lagrede rå " +
                 "Lovdata-HTML-en (issue #217). Henter ingenting eksternt. Rapporterer tall per utgang.")
    .WithOpenApi();

// [Ny, fastsatt-av-runden, 2026-09-10, issue #215] Etterfyller «Fastsatt av» for rader importert før
// feltet fantes. Reparser annet_om_dokumentet, som har vært lagret hele tiden — ingenting hentes
// eksternt. Idempotent. Rapporterer også at virksomhet_id er uendret for hver rad (kriterium 7).
app.MapPost("/api/administrasjon/fastsatt-av-etterfylling",
        async (FastsattAvEtterfyllingTjeneste tjeneste, CancellationToken ct) =>
            Results.Ok(await tjeneste.KjorAsync(ct)))
    .WithName("EtterfyllFastsattAv")
    .WithSummary("Fyller fastsatt_av/fastsatt_av_organnavn ved å reparse hjemmelslinja (issue #215). " +
                 "Rører ALDRI virksomhet_id — og teller at den er uendret, i stedet for å anta det.")
    .WithOpenApi();

// [Ny, hjemmel-validering-runden, 2026-09-10, issue #233] Peker hjemmelrelasjonene på bestemmelser
// som FINNES? Fire utfall, og bare ETT av dem er en feil — se HjemmelValideringTjeneste for hvorfor
// et enkelt gyldig/ugyldig-tall ville vært ubrukelig som kvalitetsmål.
app.MapGet("/api/administrasjon/hjemmel-validering",
        async (int? maksFeilrader, HjemmelValideringTjeneste tjeneste, CancellationToken ct) =>
            Results.Ok(await tjeneste.ValiderAsync(maksFeilrader ?? 200, ct)))
    .WithName("ValiderHjemmelrelasjoner")
    .WithSummary("Teller hjemmelrelasjoner som treffer en ekte node vs. dokumentnivå (legitimt) vs. " +
                 "mål ikke importert (legitimt) vs. node finnes ikke (ekte feil), og lister feilradene.")
    .WithOpenApi();

// [Ny, hjemmel-validering-runden, 2026-09-10, issue #233] Retter LAGREDE hjemmel-eId-er som har fått
// et setningstegn med fra kildens href («…/§1.»). Parseren gjør det samme for nye importer.
app.MapPost("/api/administrasjon/hjemmel-setningstegn-rettelse",
        async (HjemmelValideringTjeneste tjeneste, CancellationToken ct) =>
            Results.Ok(await tjeneste.RettSetningstegnAsync(ct)))
    .WithName("RettHjemmelSetningstegn")
    .WithSummary("Fjerner avsluttende punktum/komma/semikolon fra lagrede hjemmel-eId-er (issue #233) " +
                 "og rapporterer hvor mange som deretter treffer en ekte node. Idempotent.")
    .WithOpenApi();

// [Ny, issue #249, 2026-09-10] Kobler hjemmel-valideringen (issue #233) til det VARIGE
// Kildefeil-registeret — se HjemmelValideringTjeneste.RegistrerKildefeilAsync/KildefeilTjeneste.
// Idempotent: gjentatt kjøring finner de samme feilradene, men skriver ikke duplikater.
app.MapPost("/api/administrasjon/hjemmel-validering/registrer-kildefeil",
        async (HttpRequest request, HjemmelValideringTjeneste hjemmelValidering, KildefeilTjeneste kildefeil,
            RegelIdeDbContext db, CancellationToken ct) =>
        {
            var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
            if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);

            var resultat = await hjemmelValidering.RegistrerKildefeilAsync(kildefeil, bruker.Navn, ct);
            return Results.Ok(KildefeilRegistreringDto.FraResultat(resultat));
        })
    .WithName("RegistrerKildefeilFraHjemmelValidering")
    .WithSummary("Kjører hjemmel-valideringen (issue #233) på nytt og skriver hvert 'node finnes ikke'-" +
                 "funn inn i det varige Kildefeil-registeret (issue #249) via den generiske " +
                 "KildefeilTjeneste.OpprettEllerFinnAsync — idempotent, kan kjøres på nytt uten duplikater.")
    .WithOpenApi();

// ---------- Kildefeil (issue #249) — varig, søkbart register over feil funnet i selve KILDEN. ----------
// Skrivesiden er GENERISK (KildefeilTjeneste, se klassekommentaren) — dette er kun lesesiden mot
// UI-ets liste-/søkeside. Selve skrivingen skjer fra det enkelte sveipet/den enkelte valideringen som
// FINNER feilen (i dag: kun /api/administrasjon/hjemmel-validering/registrer-kildefeil over).
var kildefeil = app.MapGroup("/api/kildefeil").WithOpenApi();

kildefeil.MapGet("/", async (string? status, Guid? rettskildeId, KildefeilTjeneste tjeneste, CancellationToken ct) =>
    {
        var rader = await tjeneste.ListerAsync(status, rettskildeId, ct);
        return Results.Ok(rader.Select(KildefeilDto.FraEntitet));
    })
    .WithName("HentKildefeil")
    .WithSummary("Hele kildefeil-registeret, valgfritt filtrert på status ('Ny'/'Kjent'/'Rettet-hos-oss'/'Avvist'/" +
                 "'Venter-på-Lovdata') og/eller rettskilde. Utelatt status = alle statuser. Nyeste funn først.");

// [Ny, #429 PR 4, Johanns avgjørelse 2026-11-04 (4)] Første skrivevei for status på en kildefeil: et menneske avviser raden («ikke en
// kildefeil»). Samme tilgang som å forklare bort et funn: rollen Jurist eller publiseringstilgang. Se KildefeilTjeneste.AvvisAsync.
kildefeil.MapPost("/{id:guid}/avvis", async (Guid id, AvvisKildefeilRequest body, HttpRequest request, KildefeilTjeneste tjeneste,
        RegelIdeDbContext db, IConfiguration konfig, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        if (!FunnEndepunkter.KanVurdere(bruker, konfig))
        {
            return Results.Json(new { feil = "Å avvise en kildefeil krever rollen Jurist eller publiseringstilgang." }, statusCode: StatusCodes.Status403Forbidden);
        }
        try
        {
            var rad = await tjeneste.AvvisAsync(id, body.Begrunnelse, bruker.Navn, ct);
            return rad is null ? Results.NotFound(new { feil = $"Ingen kildefeil med id '{id}'." }) : Results.Ok(KildefeilDto.FraEntitet(rad));
        }
        catch (ArgumentException ex) { return Results.BadRequest(new { feil = ex.Message }); }
        catch (InvalidOperationException ex) { return Results.Conflict(new { feil = ex.Message }); }
    })
    .WithName("AvvisKildefeil")
    .WithSummary("Issue #429 PR 4 — et menneske avviser en kildefeil (status «Avvist»: den er ikke en kildefeil), med begrunnelse. Bare rollen "
                 + "Jurist eller publiseringsansvarlige (403 ellers). Raden slettes ikke, og mekanismen som fant den, oppretter den ikke på nytt.");

// [Ny, issue #429] Funn til vurdering — endepunktene står i FunnEndepunkter.cs.
app.MapFunnEndepunkter();
app.MapForvaltningsdatabaseEndepunkter(); // [Ny, 2026-12-07] oppslag i Forvaltningsdatabasen (Sikt), aldri hjemmel
app.MapHjemmelsstatusEndepunkter(); // [Ny, issue #472 PR 1]
// [Ny, issue #440] Aktørkøen — endepunktene står i AktorkoEndepunkter.cs.
app.MapAktorkoEndepunkter();
app.MapTilVurderingEndepunkter(); // [Ny, issue #517]
app.MapAktorsideEndepunkter(); // [Ny, issue #441]

var lovdataResynk = app.MapGroup("/api/administrasjon/lovdata-resynk").WithOpenApi();

lovdataResynk.MapGet("/", async (RegelIdeDbContext db, CancellationToken ct) =>
    {
        // Nyeste først, inntil 500 rader -- klienten paginerer selv over denne listen (samme
        // "hent alt, paginer på klienten"-mønster som NavnekandidaterListe/RettskilderListe m.fl., se
        // docs/09-design-konvensjoner.md §9). Første rad ER "pågående/siste kjøring"-status i UI-et.
        var kjoringer = await db.LovdataResynkKjoringer
            .OrderByDescending(k => k.StartetTidspunkt)
            .Take(500)
            .ToListAsync(ct);
        return Results.Ok(kjoringer.Select(LovdataResynkKjoringDto.FraEntitet));
    })
    .WithName("HentLovdataResynkHistorikk")
    .WithSummary("Kjøre-historikk for Lovdata full-resynk (Oppstart/Manuell/Planlagt), nyeste først, " +
        "inntil 500 rader. Første rad viser status for en evt. pågående kjøring.");

lovdataResynk.MapPost("/", async (HttpRequest request, IServiceScopeFactory scopeFactory,
        LovdataResynkKjoringTjeneste kjoretjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);

        if (await kjoretjeneste.ErKjoringPagaendeAsync(ct))
        {
            return Results.Conflict(new { feil = "En Lovdata-resynk kjører allerede." });
        }

        // Raden opprettes SYNKRONT her (raskt, ingen nettverkskall) slik at svaret under kan returnere
        // id-en umiddelbart -- selve arbeidet (kan ta flere minutter over hele korpuset) skjer i en EGEN
        // DI-scope via Task.Run, samme mønster/begrunnelse som LovdataFullimportBakgrunnstjeneste ved
        // oppstart. CancellationToken.None bevisst i Task.Run-en: requestens ct kanselleres når
        // responsen er sendt, og skal ikke avbryte en jobb som akkurat har startet i bakgrunnen.
        var kjoringId = await kjoretjeneste.StartKjoringAsync(LovdataResynkUtlost.Manuell, bruker.Navn, ct);

        _ = Task.Run(async () =>
        {
            using var scope = scopeFactory.CreateScope();
            var bgKjoretjeneste = scope.ServiceProvider.GetRequiredService<LovdataResynkKjoringTjeneste>();
            var bgFullimport = scope.ServiceProvider.GetRequiredService<LovdataFullimportTjeneste>();
            try
            {
                await bgKjoretjeneste.FullforKjoringAsync(kjoringId, bgFullimport.KjorAsync, CancellationToken.None);
            }
            catch
            {
                // Allerede logget (ILogger i LovdataFullimportTjeneste) og lagret som Feilet på raden
                // (LovdataResynkKjoringTjeneste.FullforKjoringAsync) -- svelges her bevisst slik at et
                // uobservert unntak fra denne detached Task.Run-en aldri velter prosessen.
            }
        });

        var kjoring = await db.LovdataResynkKjoringer.SingleAsync(k => k.Id == kjoringId, ct);
        return Results.Accepted(
            $"/api/administrasjon/lovdata-resynk/{kjoringId}", LovdataResynkKjoringDto.FraEntitet(kjoring));
    })
    .WithName("StartLovdataResynk")
    .WithSummary("Starter en full Lovdata-resynk i bakgrunnen (samme LovdataFullimportTjeneste som kjører " +
        "automatisk ved oppstart/planlagt). Returnerer UMIDDELBART en 'Pågår'-kjøring uten å vente på " +
        "hele runden (kan ta flere minutter) — poll GET / for status. 409 hvis en kjøring allerede pågår.");

// [Ny, feillogg-runden, 2026-09-10, issue #201 del A] Se LovdataImportstatusHistorikkEntitet for hele
// resonnementet — dette er "en feillogg pr. synk som kan klikkes inn på", også for HISTORISKE kjøringer
// (ikke bare den siste, til forskjell fra lovdata_importstatus sin upsert).
lovdataResynk.MapGet("/{kjoringId:guid}/feilede-dokumenter", async (Guid kjoringId, RegelIdeDbContext db, CancellationToken ct) =>
    {
        if (!await db.LovdataResynkKjoringer.AnyAsync(k => k.Id == kjoringId, ct))
        {
            return Results.NotFound(new { feil = $"Fant ingen Lovdata-resynk-kjøring med id '{kjoringId}'." });
        }

        var rader = await db.LovdataImportstatusHistorikk
            .Where(h => h.KjoringId == kjoringId)
            .OrderBy(h => h.Datokode)
            .ToListAsync(ct);
        return Results.Ok(rader.Select(LovdataImportstatusHistorikkDto.FraEntitet));
    })
    .WithName("HentLovdataResynkFeiledeDokumenter")
    .WithSummary("Feilloggen for ÉN kjøring (issue #201 del A) — datokode/tittel/eli/feilmelding for hvert " +
        "dokument som feilet AKN-importen i akkurat denne kjøringen, uansett hvor langt tilbake i tid den " +
        "er. 404 hvis kjoringId ikke finnes. Tom liste (ikke 404) hvis kjøringen fant 0 feil.");

// [Ny, aksjonskrok-runden, 2026-09-10, issue #201 del B] Bekreftelsesknappen — Johanns EKSPLISITTE valg
// (kommentar på issue #201, 2026-09-10) var et BEKREFTELSESSTEG FØR selve navnekandidat-sveipet, MOTSATT
// av issuets egen opprinnelige "fullautomatisk"-anbefaling. Kaller derfor IKKE SveipAsync fra selve
// KjorAsync-løkken (se LovdataFullimportTjeneste) — kun herfra, når en saksbehandler faktisk trykker.
lovdataResynk.MapPost("/{kjoringId:guid}/navnekandidat-sveip", async (Guid kjoringId, HttpRequest request,
        RegelIdeDbContext db, NavnekandidatOppdagelseTjeneste navnekandidatRegister, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);

        var kjoring = await db.LovdataResynkKjoringer.SingleOrDefaultAsync(k => k.Id == kjoringId, ct);
        if (kjoring is null) return Results.NotFound(new { feil = $"Fant ingen Lovdata-resynk-kjøring med id '{kjoringId}'." });

        if (kjoring.NyeRettskildeIder.Count == 0)
        {
            return Results.BadRequest(new { feil = "Denne kjøringen oppdaget ingen helt nye rettskilder — ingenting å sveipe." });
        }

        var forsokt = 0;
        var hoppetOver = 0;
        var antallTreffFunnet = 0;
        var antallNyeKandidater = 0;
        foreach (var rettskildeId in kjoring.NyeRettskildeIder)
        {
            forsokt++;
            try
            {
                var resultat = await navnekandidatRegister.SveipAsync(rettskildeId, bruker.Navn, ct);
                antallTreffFunnet += resultat.AntallTreffFunnet;
                antallNyeKandidater += resultat.AntallNyeKandidater;
            }
            catch (ArgumentException)
            {
                // Rettskilden var gjeldende/delt/nasjonal DA den ble oppdaget som "Ny" i denne kjøringen,
                // men kan i MELLOMTIDEN (før noen trykket bekreft-knappen) ha blitt erstattet av en
                // senere resynk (SveipAsync kaster da en tydelig ArgumentException — "ingen gjettet
                // fallback", §8 i CLAUDE.md). Ett slikt tilfelle skal ikke stoppe sveipet for RESTEN av
                // de nye kildene i samme kjøring.
                hoppetOver++;
            }
        }

        // Skjuler varslingsraden i UI-et etterpå (uansett om sveipet fant kandidater eller ikke — det er
        // OPPFØLGINGEN som er gjort, se LovdataResynkKjoringEntitet.NyeKilderSveipUtfortTidspunkt).
        // Attribuert til DEN FAKTISKE brukeren som trykket, ikke en systembruker-konstant -- til forskjell
        // fra selve fullimporten er dette nå en eksplisitt menneskelig handling (Johanns beslutning).
        kjoring.NyeKilderSveipUtfortTidspunkt = DateTimeOffset.UtcNow;
        kjoring.NyeKilderSveipUtfortAv = bruker.Navn;
        await db.SaveChangesAsync(ct);

        return Results.Ok(new KjorNyeKilderSveipResultatDto(forsokt, hoppetOver, antallTreffFunnet, antallNyeKandidater));
    })
    .WithName("KjorLovdataResynkNyeKilderSveip")
    .WithSummary("Bekreftelsesknappen for aksjonskroken (issue #201 del B, Johanns eksplisitte valg — " +
        "BEKREFTELSESSTEG før sveip, ikke fullautomatisk): kaller NavnekandidatOppdagelseTjeneste.SveipAsync " +
        "for nøyaktig de rettskildene som fikk utfall 'Ny' i denne kjøringen, og attribuerer treffene til " +
        "den innloggede brukeren. Idempotent å trykke flere ganger (selve sveipet er det). 404 ukjent " +
        "kjøring, 400 hvis kjøringen ikke oppdaget noen nye kilder.");

var lovdataResynkInnstilling = app.MapGroup("/api/administrasjon/lovdata-resynk/innstilling").WithOpenApi();

lovdataResynkInnstilling.MapGet("/", async (LovdataResynkInnstillingTjeneste tjeneste, CancellationToken ct) =>
        Results.Ok(LovdataResynkInnstillingDto.FraEntitet(await tjeneste.HentAsync(ct))))
    .WithName("HentLovdataResynkInnstilling")
    .WithSummary("Database-lagret frekvensinnstilling for automatisk Lovdata-resynk — IntervallTimer null/0 = aldri.");

lovdataResynkInnstilling.MapPut("/", async (HttpRequest request, OppdaterLovdataResynkInnstillingRequest body,
        LovdataResynkInnstillingTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);

        try
        {
            var innstilling = await tjeneste.OppdaterAsync(body.IntervallTimer, bruker.Navn, ct);
            return Results.Ok(LovdataResynkInnstillingDto.FraEntitet(innstilling));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OppdaterLovdataResynkInnstilling")
    .WithSummary("Endrer hvor ofte Lovdata-resynk skal kjøre automatisk (LovdataResynkPlanleggerBakgrunnstjeneste " +
        "sjekker denne hver time) — lagres i database, ikke appsettings, slik at det kan endres uten redeploy.");

// ---------- Eksterne kilder — rått høstelag for skjema-/tjenestekatalog (docs/13-backlog.md), ----------
// ---------- ENNÅ IKKE koblet til domenemodellen (docs/17/docs/18 fortsatt uavklart). Trigges på ----------
// ---------- forespørsel, ikke ved oppstart — samme begrunnelse som lovdata-katalogen over.       ----------

var eksterneKilder = app.MapGroup("/api/eksterne-kilder").WithOpenApi();

eksterneKilder.MapPost("/oppgaveregister/hent", async (OppgaveregisterHenter henter, CancellationToken ct) =>
    {
        var resultat = await henter.HentAlleSkjemaAsync(ct);
        return Results.Ok(new EksternKildeHostingResultatDto(resultat.Nye, resultat.Oppdaterte, resultat.Uendret));
    })
    .WithName("HentOppgaveregisterSkjema")
    .WithSummary("Høster alle skjemaer fra Oppgaveregisteret (Brønnøysundregistrene) inn som rå, uforandrede " +
        "kildeposter — idempotent upsert på (kildetype, ekstern_id). Ikke koblet til domenemodellen ennå.");

eksterneKilder.MapPost("/altinn-ressurser/hent", async (AltinnRessursHenter henter, CancellationToken ct) =>
    {
        var resultat = await henter.HentAlleRessurserAsync(ct);
        return Results.Ok(new EksternKildeHostingResultatDto(resultat.Nye, resultat.Oppdaterte, resultat.Uendret));
    })
    .WithName("HentAltinnRessurser")
    .WithSummary("Høster alle AltinnApp-ressurser fra Altinns ressursregister (tjenesteoversikten.no) inn som " +
        "rå, uforandrede kildeposter — idempotent upsert på (kildetype, ekstern_id). Ikke koblet til domenemodellen ennå.");

eksterneKilder.MapPost("/oppgaveregister/koble-til-handlinger", async (RegelIdeDbContext db, CancellationToken ct) =>
        Results.Ok(OppgaveregisterHandlingSeedResultatDto.FraResultat(await OppgaveregisterHandlingSeed.SeedAsync(db, ct))))
    .WithName("KobleOppgaveregisterTilHandlinger")
    .WithSummary("Kobler allerede høstede Oppgaveregister-skjemaer (POST .../oppgaveregister/hent MÅ ha kjørt først) " +
        "inn i domenemodellen som ekte Handling-rader — eksakt match mot Virksomhet (organisasjonsnummer) og " +
        "Rettskilde (Eli), én samlende Tjeneste per eiende virksomhet. Idempotent, se OppgaveregisterHandlingSeed " +
        "for treffrate-forklaringen (lav rettskilde-/virksomhet-treffrate er forventet, avhenger av hvor mye av " +
        "Lovdata-/virksomhetsregisteret som faktisk er importert i denne instansen).");

// [Ny, issue #294] Konvertering for de tre strukturelt identiske, allerede høstede kildene
// (kommune_tjeneste/fylkeskommune_dialogtjeneste/statsforvalter_tjeneste) — speil av
// /oppgaveregister/koble-til-handlinger over, men ÉN parametrisert rute for alle tre (se
// EksternTjenestelisteHandlingSeed sin klassekommentar for hvorfor én delt klasse holder). Et ukjent
// {kildetype}-argument gir 400, ikke 404 — samme ArgumentException-håndtering som ellers i filen.
eksterneKilder.MapPost("/{kildetype}/koble-til-handlinger", async (string kildetype, RegelIdeDbContext db, CancellationToken ct) =>
    {
        try
        {
            var resultat = await EksternTjenestelisteHandlingSeed.SeedAsync(db, kildetype, ct);
            return Results.Ok(EksternTjenestelisteHandlingSeedResultatDto.FraResultat(resultat));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KobleEksternTjenestelisteTilHandlinger")
    .WithSummary("Kobler allerede høstede kommune-/fylkeskommune-/statsforvalter-skjema (POST .../{kildetype}/hent " +
        "ELLER .../importer MÅ ha kjørt først, se de respektive høste-endepunktene) inn i domenemodellen som ekte " +
        "Handling-rader — eksakt match mot Virksomhet (organisasjonsnummer), én samlende, kildetype-navngitt " +
        "plassholder-Tjeneste per eiende/tilbydende virksomhet. kildetype må være én av: " +
        "kommune_tjeneste | fylkeskommune_dialogtjeneste | statsforvalter_tjeneste. Idempotent, se " +
        "EksternTjenestelisteHandlingSeed for statsforvalter-dupliseringen per tilbyder-embete.");

eksterneKilder.MapDelete("/{kildetype}/konverterte-tjenester", async (string kildetype, RegelIdeDbContext db, CancellationToken ct) =>
    {
        try
        {
            var resultat = await EksternTjenestelisteHandlingSeed.SlettKonverterteAsync(db, kildetype, ct);
            return Results.Ok(EksternTjenestelisteSlettResultatDto.FraResultat(resultat));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("SlettKonverterteEksterneTjenester")
    .WithSummary("Massesletter ALLE Handling-rader (og tomme plassholder-Tjenester) som stammer fra en tidligere " +
        "/{kildetype}/koble-til-handlinger-kjøring for den angitte kildetypen — for når selve konverteringslogikken " +
        "endres og gamle rader må bort helt. Rører ALDRI selve EksternKilde-radene (rå-høstingen), kun de avledede " +
        "domeneradene — en ny konverteringskjøring kan derfor starte helt på nytt uten å re-høste.");

eksterneKilder.MapPost("/altinn-skjemaoversikt/hent", async (AltinnSkjemaoversiktHenter henter, CancellationToken ct) =>
    {
        var resultat = await henter.HentAltAsync(ct);
        return Results.Ok(new EksternKildeHostingResultatDto(resultat.Nye, resultat.Oppdaterte, resultat.Uendret));
    })
    .WithName("HentAltinnSkjemaoversikt")
    .WithSummary("Kryper hele Altinns skjemaoversikt (info.altinn.no/skjemaoversikt, ~800+ tjenestesider) og " +
        "høster hver tjenesteside inn som en strukturert kildepost — SYNKRONT, langvarig kall (trenger lang " +
        "klient-timeout), lagrer inkrementelt per etat. Idempotent, trygt å kjøre på nytt ved avbrudd.");

eksterneKilder.MapPost("/statsforvalter-tjenester/importer", async (HttpRequest request, TjenestelisteImporter importer, CancellationToken ct) =>
    {
        using var leser = new StreamReader(request.Body);
        var raaJson = await leser.ReadToEndAsync(ct);
        var resultat = await importer.ImporterAsync(raaJson, TjenestelisteImporter.Statsforvalter, ct);
        return Results.Ok(new TjenestelisteHostingResultatDto(resultat.Nye, resultat.Oppdaterte, resultat.Uendret, resultat.TilbydereMedManglendeOrgnummer));
    })
    .WithName("ImporterStatsforvalterTjenester")
    .WithSummary("Importerer Statsforvalternes 'skjema og tjenester'-oversikt fra en rå JSON-array-body — " +
        "FIL-basert, ikke URL-basert (Johanns egen eksterne Python-skrape leverer filen periodisk, ingen " +
        "stabil offentlig URL denne appen kan polle selv). Idempotent upsert på (kildetype, url). Ikke " +
        "koblet til domenemodellen ennå. Rapporterer også antall tilbys_av-oppføringer med manglende " +
        "organisasjonsnummer — et kjent oppstrøms-skjørhetstilfelle, aldri behandlet som en gyldig identifikator.");

eksterneKilder.MapPost("/fylkeskommune-tjenester/importer", async (HttpRequest request, TjenestelisteImporter importer, CancellationToken ct) =>
    {
        using var leser = new StreamReader(request.Body);
        var raaJson = await leser.ReadToEndAsync(ct);
        var resultat = await importer.ImporterAsync(raaJson, TjenestelisteImporter.FylkeskommuneDialog, ct);
        return Results.Ok(new TjenestelisteHostingResultatDto(resultat.Nye, resultat.Oppdaterte, resultat.Uendret, resultat.TilbydereMedManglendeOrgnummer));
    })
    .WithName("ImporterFylkeskommuneTjenester")
    .WithSummary("Importerer fylkeskommunenes 'dialog'-kontaktskjema-oversikt fra en rå JSON-array-body — " +
        "strukturelt identisk fil-basert kilde som Statsforvalter-tjenester (samme Johann-eksterne-skrape-" +
        "mønster, ingen stabil offentlig URL denne appen kan polle selv), delt implementasjon via " +
        "TjenestelisteImporter. Idempotent upsert på (kildetype, url). Ikke koblet til domenemodellen ennå. " +
        "Rapporterer også antall tilbys_av-oppføringer med manglende organisasjonsnummer, selv om empirisk " +
        "alle rader i denne kilden har nøyaktig én tilbyder.");

eksterneKilder.MapPost("/kommune-tjenester/importer", async (HttpRequest request, KommuneTjenesteHenter henter, CancellationToken ct) =>
    {
        using var leser = new StreamReader(request.Body);
        var raaJson = await leser.ReadToEndAsync(ct);
        var resultat = await henter.ImporterAsync(raaJson, ct);
        return Results.Ok(new KommuneTjenesteHostingResultatDto(resultat.Nye, resultat.Oppdaterte, resultat.Uendret, resultat.RecordsMedManglendeOrganisasjonsnummer));
    })
    .WithName("ImporterKommuneTjenester")
    .WithSummary("Importerer kommune.no-tjenester fra en rå JSON-body — array av KOMMUNE-objekter, hver med " +
        "egen records[]-liste (ikke et bart tjeneste-array som Statsforvalter/fylkeskommune-kildene). FIL-basert " +
        "(Johanns eget eksterne skrapeskript mot ~327 kommune.no-nettsteder, ingen stabil offentlig URL denne " +
        "appen kan polle selv). Idempotent upsert på (kildetype, organisasjonsnummer::url) — en sammensatt nøkkel, " +
        "IKKE url alene, fordi to reelt distinkte kommuner (begge \"Herøy\") deler samme url-mønster i " +
        "produksjonsdataene. Ikke koblet til domenemodellen ennå. Rapporterer også antall records hvis eiende " +
        "kommune mangler organisasjonsnummer (empirisk null i produksjon, men aldri stille antatt).");

eksterneKilder.MapGet("/", async (string? kildetype, RegelIdeDbContext db, CancellationToken ct, int start = 0, int antall = 50) =>
    {
        var faktiskStart = Math.Max(start, 0);
        var faktiskAntall = antall <= 0 ? 50 : Math.Min(antall, 200);

        var sporring = db.EksterneKilder.AsQueryable();
        if (!string.IsNullOrWhiteSpace(kildetype)) sporring = sporring.Where(k => k.Kildetype == kildetype);

        var totalt = await sporring.CountAsync(ct);
        var rader = await sporring
            .OrderBy(k => k.Kildetype).ThenBy(k => k.EksternId)
            .Skip(faktiskStart).Take(faktiskAntall)
            .ToListAsync(ct);

        return Results.Ok(new EksternKildeListeDto(totalt, rader.Select(EksternKildeDto.FraEntitet).ToList()));
    })
    .WithName("ListEksterneKilder")
    .WithSummary("Paginert liste over høstede rå kildeposter, valgfritt filtrert på kildetype (start/antall, default 50, maks 200).");

// ---------- Håndbok/rundskriv-forfatterflyt (2026-07-26, docs/03-domenemodell.md §1.1.1) ----------
// ---------- krever X-Bruker-Id for attribusjon, samme mønster som import/tagging over.       ----------

var handboker = app.MapGroup("/api/handboker").WithOpenApi();

handboker.MapPost("/", async (HttpRequest request, OpprettHandbokRequest body,
        HandbokForfatterTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var handbok = await tjeneste.OpprettHandbokAsync(body.Tittel, bruker.VirksomhetId, bruker.Navn, ct: ct);
            return Results.Created($"/api/rettskilder/{handbok.Id}", new { id = handbok.Id });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OpprettHandbok")
    .WithSummary("Oppretter en ny håndbok/rundskriv (AK-3.3.8) — kildetype='Rundskriv', ingen importpipeline.");

handboker.MapPost("/{id:guid}/kapitler", async (Guid id, HttpRequest request, OpprettKapittelNodeRequest body,
        HandbokForfatterTjeneste tjeneste, RettskildeRepository repo, RegelIdeDbContext db, CancellationToken ct) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen håndbok med id '{id}'." });
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var node = await tjeneste.OpprettKapittelNodeAsync(id, body.ParentNodeId, body.Nummer, body.Overskrift, bruker.Navn, ct);
            return Results.Created($"/api/rettskilder/{id}/noder/oppslag?eid={Uri.EscapeDataString(node.Eid)}", RettskildeNodeDto.FraEntitet(node));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OpprettHandbokKapittel")
    .WithSummary("Oppretter en kapittel-/underinndelingsnode i håndbokens eget tre.");

handboker.MapPost("/{id:guid}/kommentarer", async (Guid id, HttpRequest request, OpprettKommentarNodeRequest body,
        HandbokForfatterTjeneste tjeneste, RettskildeRepository repo, RegelIdeDbContext db, CancellationToken ct) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen håndbok med id '{id}'." });
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var resultat = await tjeneste.OpprettKommentarNodeAsync(id, body.ParentNodeId, body.Nummer, body.Overskrift,
                body.TekstHtml, body.Dokumenttype, body.FesteNiva, body.Marginord, bruker.Navn, ct);
            var dto = RettskildeNodeDto.FraEntitet(resultat.Node) with { HandbokMetadata = HandbokKommentarMetadataDto.FraEntitet(resultat.Metadata) };
            return Results.Created($"/api/rettskilder/{id}/noder/oppslag?eid={Uri.EscapeDataString(resultat.Node.Eid)}", dto);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OpprettHandbokKommentar")
    .WithSummary("Oppretter en kommentarseksjon, versjon 1 (AK-3.3.8/3.3.11). Tekst saneres server-side.");

handboker.MapPut("/{id:guid}/kommentarer/{nodeId:guid}", async (Guid id, Guid nodeId, HttpRequest request, RedigerKommentarNodeRequest body,
        HandbokForfatterTjeneste tjeneste, RettskildeRepository repo, RegelIdeDbContext db, CancellationToken ct) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen håndbok med id '{id}'." });
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var resultat = await tjeneste.RedigerKommentarNodeAsync(nodeId, body.TekstHtml, body.Overskrift,
                body.Dokumenttype, body.FesteNiva, body.Marginord, bruker.Navn, ct);
            var dto = RettskildeNodeDto.FraEntitet(resultat.Node) with { HandbokMetadata = HandbokKommentarMetadataDto.FraEntitet(resultat.Metadata) };
            return Results.Ok(dto);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("RedigerHandbokKommentar")
    .WithSummary("Redigerer en kommentarseksjon — oppretter alltid en ny node-versjon (AK-3.3.10), aldri in-place.");

// eid som query-parameter, ikke rutesegment — samme begrunnelse som /{id}/noder/oppslag over.
handboker.MapGet("/{id:guid}/kommentarer/versjoner", async (Guid id, string eid,
        HandbokForfatterTjeneste tjeneste, RettskildeRepository repo, CancellationToken ct) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen håndbok med id '{id}'." });
        var versjoner = await tjeneste.HentVersjonshistorikkAsync(id, eid, ct);
        return Results.Ok(versjoner.Select(RettskildeNodeDto.FraEntitet));
    })
    .WithName("HentHandbokKommentarVersjoner")
    .WithSummary("Lister alle versjoner av en kommentarseksjon, nyeste først — AK-3.3.10 \"Se tidligere versjoner\".");

handboker.MapPost("/{id:guid}/kommentarer/{nodeId:guid}/lovreferanser", async (Guid id, Guid nodeId, KobleLovreferanseRequest body,
        HandbokForfatterTjeneste tjeneste, RettskildeRepository repo, CancellationToken ct) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen håndbok med id '{id}'." });
        try
        {
            var referanse = await tjeneste.KobleLovreferanseAsync(nodeId, body.TilRettskildeId, body.TilEid, ct);
            return Results.Created($"/api/rettskilder/{id}/referanser", RettskildeReferanseDto.FraEntitet(referanse));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KobleHandbokLovreferanse")
    .WithSummary("Kobler en kommentarseksjon til én paragraf i en Lov/Forskrift (AK-3.3.9) — samme mekanisme som interne kryssreferanser.");

handboker.MapDelete("/{id:guid}/kommentarer/{nodeId:guid}/lovreferanser/{referanseId:guid}", async (Guid referanseId,
        HandbokForfatterTjeneste tjeneste, CancellationToken ct) =>
    {
        try
        {
            return await tjeneste.FjernLovreferanseAsync(referanseId, ct)
                ? Results.NoContent()
                : Results.NotFound(new { feil = $"Ingen lovreferanse med id '{referanseId}'." });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("FjernHandbokLovreferanse")
    .WithSummary("Fjerner en lovreferanse-kobling fra en kommentarseksjon. Kilde-referanser (Opprinnelse='import') kan ikke fjernes.");

handboker.MapPost("/{id:guid}/kommentarer/{nodeId:guid}/revisjonsmerke", async (Guid id, Guid nodeId, HttpRequest request, SettRevisjonsmerkeRequest body,
        HandbokForfatterTjeneste tjeneste, RettskildeRepository repo, RegelIdeDbContext db, CancellationToken ct) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen håndbok med id '{id}'." });
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            await tjeneste.SettRevisjonsmerkeAsync(nodeId, body.Revisjonsgrunn, bruker.Navn, ct);
            return Results.NoContent();
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("SettHandbokRevisjonsmerke")
    .WithSummary("Manuell «Må revideres»-merking (AK-3.3.12, v1-forenkling — ikke automatisk påvirkningsanalyse).");

handboker.MapPost("/{id:guid}/kommentarer/{nodeId:guid}/publiser", async (Guid id, Guid nodeId, HttpRequest request, PubliserKommentarRequest body,
        HandbokForfatterTjeneste tjeneste, RettskildeRepository repo, RegelIdeDbContext db, CancellationToken ct) =>
    {
        if (await repo.FinnAsync(id) is null) return Results.NotFound(new { feil = $"Ingen håndbok med id '{id}'." });
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            await tjeneste.PubliserKommentarAsync(nodeId, body.GodkjentAv, bruker.Navn, ct);
            return Results.NoContent();
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("PubliserHandbokKommentar")
    .WithSummary("Publiserer en kommentarseksjon. Bindende seksjoner krever registrert godkjenner (AK-3.3.11).");

handboker.MapGet("/{id:guid}/rettskilder", async (Guid id, HandbokForfatterTjeneste tjeneste, CancellationToken ct) =>
        Results.Ok((await tjeneste.HentRettskildeomfangAsync(id, ct)).Select(HandbokRettskildeomfangDto.FraEntitet)))
    .WithName("HentHandbokRettskildeomfang")
    .WithSummary("Lister hvilke rettskilder en håndbok som helhet omhandler.");

handboker.MapPost("/{id:guid}/rettskilder", async (Guid id, HttpRequest request, LeggTilRettskildeomfangRequest body,
        HandbokForfatterTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var omfang = await tjeneste.LeggTilRettskildeomfangAsync(id, body.TilRettskildeId, bruker.Navn, ct);
            return Results.Created($"/api/handboker/{id}/rettskilder/{omfang.Id}", HandbokRettskildeomfangDto.FraEntitet(omfang));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("LeggTilHandbokRettskildeomfang")
    .WithSummary("Deklarerer at håndboken som helhet omhandler en gitt rettskilde.");

handboker.MapDelete("/{id:guid}/rettskilder/{omfangId:guid}", async (Guid omfangId, HandbokForfatterTjeneste tjeneste, CancellationToken ct) =>
        await tjeneste.FjernRettskildeomfangAsync(omfangId, ct) ? Results.NoContent() : Results.NotFound(new { feil = $"Ingen rettskildeomfang med id '{omfangId}'." }))
    .WithName("FjernHandbokRettskildeomfang")
    .WithSummary("Fjerner en rettskilde fra håndbokens omfang.");

// ---------- Tjenesteregister (CPSV-AP-NO, docs/03-domenemodell.md §1.5) — byggesteg 2 ----------
// ---------- krever X-Bruker-Id — en tjeneste er alltid virksomhetens eget arbeidsprodukt (§0.1). ----------

var tjenester = app.MapGroup("/api/tjenester").WithOpenApi();

// [Ny, barnehagedemoen PR 2, Johanns avgjørelse 2026-12-02, docs/17 §5.6 punkt 2] Mastertjenester er skrivebeskyttet i API-et: alle
// skrivende kall på /api/tjenester/{id}/… avvises med 409 når {id} er en master. Unntaket er /{id}/godkjenning (et menneskes vurdering, ikke
// en endring av innholdet). Bare fasitimporten skriver mastere. Kall som peker på en underrad (regelverksreferanse) sjekkes i tjenestelaget.
tjenester.AddEndpointFilter(async (kontekst, neste) =>
{
    var http = kontekst.HttpContext;
    if (!HttpMethods.IsGet(http.Request.Method)
        && http.Request.RouteValues.TryGetValue("id", out var rute) && Guid.TryParse(rute?.ToString(), out var tjenesteId)
        && !(http.Request.Path.Value ?? "").EndsWith("/godkjenning", StringComparison.Ordinal))
    {
        var db = http.RequestServices.GetRequiredService<RegelIdeDbContext>();
        if (await db.Tjenester.AnyAsync(t => t.Id == tjenesteId && t.Tjenestenivaa == Tjenestenivaer.Master, http.RequestAborted))
        {
            return Results.Conflict(new { feil = $"Tjeneste '{tjenesteId}' er en mastertjeneste. Den er skrivebeskyttet; bare fasitimporten kan endre den." });
        }
    }
    return await neste(kontekst);
});

tjenester.MapGet("/mastere", async (string? forvaltningsniva, TjenesteregisterTjeneste tjeneste, CancellationToken ct) =>
        Results.Ok((await tjeneste.ListerMastereAsync(forvaltningsniva, ct)).Select(TjenesteDto.FraEntitet)))
    .WithName("HentMastertjenester")
    .WithSummary("Barnehagedemoen PR 2 (docs/17 §5.6 punkt 1): mastertjenestene på samlenivå, eventuelt for ett forvaltningsnivå (KL-FORVALTNINGSNIVA).");

tjenester.MapPost("/{id:guid}/godkjenning", async (Guid id, HttpRequest request, SettTjenestegodkjenningRequest body,
        TjenesteregisterTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var t = await tjeneste.SettGodkjenningAsync(id, body.Godkjenning, bruker.Navn, ct);
            return t is null ? Results.NotFound(new { feil = $"Ingen tjeneste med id '{id}'." }) : Results.Ok(TjenesteDto.FraEntitet(t));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("SettTjenestegodkjenning")
    .WithSummary("Barnehagedemoen PR 2: godkjenn eller avvis en tjeneste (også en master). «faglig_vurdert» settes bare av fasitimporten.");

tjenester.MapGet("/", async (HttpRequest request, TjenesteregisterTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        // 2026-08-22, Johanns eksplisitte avklaring: åpen lesing tvers av ALLE virksomheter (samme
        // holdning som GET /api/handlinger allerede har) — kun SKRIVING (Oppdater/status/rotnode) er
        // fortsatt scopet til pålogget virksomhet, se sikkerhetsfiksen i TjenesteregisterTjeneste.
        var liste = await tjeneste.ListerAlleAsync(ct);
        // [ENDRET, URI-en i appen 2027-01-02, docs/43 §7] En instans får masterens URI (FellesUri), også når masteren er flyttet (historisk).
        var felles = await TjenesteUriRegister.Standard.ForMastereAsync(db.Tjenester,
            liste.Where(t => t.MasterTjenesteId is not null).Select(t => t.MasterTjenesteId!.Value).ToList(), ct);
        return Results.Ok(liste.Select(t => TjenesteDto.FraEntitet(t) with
        {
            FellesUri = t.MasterTjenesteId is { } m ? felles.GetValueOrDefault(m) : null,
        }));
    })
    .WithName("HentTjenester")
    .WithSummary("Lister ALLE tjenester tvers av alle virksomheter (åpen lesing). Skriving er fortsatt " +
        "scopet til pålogget virksomhet.");

// [Ny, URI-en i appen 2027-01-02, docs/43 §7] Den stabile URI-en for tjenestesiden: masterens egen, eller masterens for en instans. Leser
// tjenesten og masteren uansett entitetsstatus, fordi en instans av en flyttet (historisk) master skal vise status «flyttet». Ren lesing; URI-en
// kommer fra det innebygde registeret (TjenesteUriRegister), ikke fra basen.
tjenester.MapGet("/{id:guid}/uri", async (Guid id, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var t = await db.Tjenester.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new { x.Id, x.Tjenestenivaa, x.OppdagelsesKilde, x.MasterTjenesteId }).FirstOrDefaultAsync(ct);
        if (t is null) return Results.NotFound(new { feil = $"Ingen tjeneste med id '{id}'." });
        var register = TjenesteUriRegister.Standard;
        FellesTjenesteDto? felles = null;
        if (t.MasterTjenesteId is { } masterId)
        {
            var m = await db.Tjenester.AsNoTracking().Where(x => x.Id == masterId)
                .Select(x => new { x.Id, x.Tittel, x.Entitetsstatus, x.Tjenestenivaa, x.OppdagelsesKilde }).FirstOrDefaultAsync(ct);
            if (m is not null)
                felles = new FellesTjenesteDto(m.Id, m.Tittel, m.Entitetsstatus,
                    m.Tjenestenivaa == Tjenestenivaer.Master ? register.ForKilde(m.OppdagelsesKilde) : null);
        }
        var egen = t.Tjenestenivaa == Tjenestenivaer.Master ? register.ForKilde(t.OppdagelsesKilde) : null;
        return Results.Ok(new TjenesteUriSvarDto(t.Id, t.Tjenestenivaa, egen, felles));
    })
    .WithName("HentTjenesteUri")
    .WithSummary("docs/43 §7: den stabile URI-en fra registeret for en master, og masterens URI («Felles tjeneste») for en instans, også når " +
        "masteren er flyttet eller avviklet. Null når tjenesten ikke har URI.");

tjenester.MapGet("/{id:guid}", async (Guid id, TjenesteregisterTjeneste tjeneste, CancellationToken ct) =>
    {
        var t = await tjeneste.FinnAsync(id, ct);
        return t is null ? Results.NotFound(new { feil = $"Ingen tjeneste med id '{id}'." }) : Results.Ok(TjenesteDto.FraEntitet(t));
    })
    .WithName("HentTjeneste")
    .WithSummary("Henter én tjeneste.");

tjenester.MapGet("/sok-tverr-tenant", async (string q, TjenesteregisterTjeneste tjeneste, CancellationToken ct) =>
    {
        var treff = await tjeneste.SokTverrTenantAsync(q, ct);
        return Results.Ok(treff.Select(TjenesteTverrTenantTreffDto.FraTreff));
    })
    .WithName("SokTjenesterTverrTenant")
    .WithSummary("Søker i PUBLISERTE tjenester fra ALLE virksomheter (ikke bare egen) — for å finne en annen " +
        "virksomhets tjeneste som mål for en tjenesteavhengighet. Utkast/andre statuser fra andre virksomheter " +
        "forblir usynlige, samme virksomhet-isolasjons-default som docs/02 §0.1.");

tjenester.MapPost("/", async (HttpRequest request, TjenesteRequest body, TjenesteregisterTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var t = await tjeneste.OpprettAsync(bruker.VirksomhetId, body.Tittel, body.Beskrivelse, body.KompetentMyndighet,
                body.Output, body.Tjenestetype, body.Malgruppe, body.Kanaler, body.Kostnad, body.Behandlingstid,
                body.Kontaktpunkt, body.KonsekvensVedBrudd, body.Sprak, bruker.Navn, ct,
                body.Livshendelser, body.LosKlassifisering, body.Tjenesteomrade,
                body.Type, body.Formal, body.Innhold, body.EgneInnholdselementer);
            return Results.Created($"/api/tjenester/{t.Id}", TjenesteDto.FraEntitet(t));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OpprettTjeneste")
    .WithSummary("Oppretter en ny tjeneste (utkast).");

tjenester.MapPut("/{id:guid}", async (Guid id, HttpRequest request, TjenesteRequest body, TjenesteregisterTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var t = await tjeneste.OppdaterAsync(id, bruker.VirksomhetId, body.Tittel, body.Beskrivelse, body.KompetentMyndighet, body.Output,
                body.Tjenestetype, body.Malgruppe, body.Kanaler, body.Kostnad, body.Behandlingstid, body.Kontaktpunkt,
                body.KonsekvensVedBrudd, body.Sprak, bruker.Navn, ct,
                body.Livshendelser, body.LosKlassifisering, body.Tjenesteomrade,
                body.Type, body.Formal, body.Innhold, body.EgneInnholdselementer);
            return t is null ? Results.NotFound(new { feil = $"Ingen tjeneste med id '{id}'." }) : Results.Ok(TjenesteDto.FraEntitet(t));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OppdaterTjeneste")
    .WithSummary("Oppdaterer en tjeneste.");

tjenester.MapPost("/{id:guid}/status", async (Guid id, HttpRequest request, SettStatusRequest body, TjenesteregisterTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var t = await tjeneste.SettStatusAsync(id, bruker.VirksomhetId, body.Status, bruker.Navn, ct, body.GodkjentAv);
            return t is null ? Results.NotFound(new { feil = $"Ingen tjeneste med id '{id}'." }) : Results.Ok(TjenesteDto.FraEntitet(t));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("SettTjenesteStatus")
    .WithSummary("Endrer status (§3.1 i domenemodellen).");

tjenester.MapDelete("/{id:guid}/forslag", async (Guid id, HttpRequest request, TjenesteregisterTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var slettet = await tjeneste.SlettForslagAsync(id, bruker.VirksomhetId, ct);
            return slettet ? Results.NoContent() : Results.NotFound(new { feil = $"Ingen tjeneste med id '{id}'." });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("SlettTjenesteforslag")
    .WithSummary(
        "Hard-sletter en tjeneste som FORTSATT står som et ubehandlet forslag (foreslatt_av_ai/" +
        "foreslatt_av_annen_virksomhet) — enten eieren selv, eller virksomheten som faktisk kjørte " +
        "importen (tverr-virksomhet), kan slette. Ikke en 'Avvis'-erstatning (den tilbakestiller kun " +
        "status og beholder innholdet) — for opprydding etter en import-test.");

tjenester.MapGet("/{id:guid}/regelverksreferanser", async (Guid id, TjenesteregisterTjeneste tjeneste, CancellationToken ct) =>
        Results.Ok((await tjeneste.RegelverksreferanserForAsync(id, ct)).Select(TjenesteRegelverksreferanseDto.FraEntitet)))
    .WithName("HentTjenesteRegelverksreferanser")
    .WithSummary("Lister tjenestens regelverksreferanser.");

tjenester.MapPost("/{id:guid}/regelverksreferanser", async (Guid id, KobleRegelverksreferanseRequest body, TjenesteregisterTjeneste tjeneste, CancellationToken ct) =>
    {
        try
        {
            var r = await tjeneste.KobleRegelverksreferanseAsync(id, body.TilRettskildeId, body.TilEid, ct, body.Felt);
            return Results.Created($"/api/tjenester/{id}/regelverksreferanser", TjenesteRegelverksreferanseDto.FraEntitet(r));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KobleTjenesteRegelverksreferanse")
    .WithSummary("Kobler tjenesten til en paragraf i en Lov/Forskrift.");

tjenester.MapDelete("/regelverksreferanser/{referanseId:guid}", async (Guid referanseId, TjenesteregisterTjeneste tjeneste, CancellationToken ct) =>
        await tjeneste.FjernRegelverksreferanseAsync(referanseId, ct) ? Results.NoContent() : Results.NotFound(new { feil = $"Ingen regelverksreferanse med id '{referanseId}'." }))
    .WithName("FjernTjenesteRegelverksreferanse")
    .WithSummary("Fjerner en regelverksreferanse-kobling.");

// ---------- Regelverksreferanseforslag (issue #286) — KI-forslag-kø for EKSISTERENDE tjenester ----------
// uten regelverksreferanser. Egen kandidatkø (TjenesteRegelverksreferanseForslagEntitet), samme
// mønster som /api/begrep-definisjon-relasjoner (issue #212) — se
// TjenesteRegelverksreferanseforslagTjeneste sin klassekommentar for hele resonnementet.

tjenester.MapGet("/regelverksreferanse-forslag", async (string? status, HttpRequest request,
        TjenesteRegelverksreferanseforslagTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        // Samme eksplisitte "utelatt = kun Venter, 'Alle' = ingen filter"-mønster som
        // GET /api/begrep-definisjon-relasjoner. Scopet til EGEN virksomhet — en Tjeneste er alltid én
        // bestemt virksomhets eget arbeidsprodukt (§0.1), se ListerAsync sin doc-kommentar.
        var effektivStatus = string.IsNullOrEmpty(status) ? "Venter" : status;
        var statusFilter = effektivStatus == "Alle" ? null : effektivStatus;
        var rader = await tjeneste.ListerMedTjenesteAsync(bruker.VirksomhetId, statusFilter, ct);
        return Results.Ok(rader.Select(r => TjenesteRegelverksreferanseForslagDto.FraEntitet(r.Forslag, r.Tjeneste)));
    })
    .WithName("HentTjenesteRegelverksreferanseForslag")
    .WithSummary("Kandidatkø (egen virksomhet) for KI-foreslåtte regelverksreferanser på EKSISTERENDE tjenester " +
        "uten koblinger (issue #286). status utelatt = kun 'Venter'; status='Alle' = ingen statusfilter.");

tjenester.MapPost("/regelverksreferanse-forslag/kjor", async (HttpRequest request, KjorRegelverksreferanseforslagRequest body,
        TjenesteRegelverksreferanseforslagTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var resultat = await tjeneste.KjorForslagAsync(bruker.VirksomhetId, body.RettskildeIder, bruker.Navn, ct);
            return Results.Ok(KjorRegelverksreferanseforslagResponsDto.FraResultat(resultat));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KjorTjenesteRegelverksreferanseforslag")
    .WithSummary("Kjører «Foreslå regelverksreferanser»-agenten for egen virksomhets tjenester uten " +
        "regelverksreferanser, mot kandidatparagrafer (embedding-innsnevret) fra valgte rettskilder. Idempotent.");

tjenester.MapPost("/regelverksreferanse-forslag/{id:guid}/godkjenn", async (Guid id, HttpRequest request,
        TjenesteRegelverksreferanseforslagTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var oppdatert = await tjeneste.GodkjennAsync(id, bruker.Navn, ct);
            return oppdatert is null ? Results.NotFound(new { feil = $"Ingen forslag med id '{id}'." }) : Results.Ok(new { oppdatert.Id, oppdatert.Status });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("GodkjennTjenesteRegelverksreferanseforslag")
    .WithSummary("Bekrefter forslaget — oppretter den ekte TjenesteRegelverksreferanseEntitet-koblingen via " +
        "TjenesteregisterTjeneste.KobleRegelverksreferanseAsync.");

tjenester.MapPost("/regelverksreferanse-forslag/{id:guid}/avvis", async (Guid id, HttpRequest request,
        TjenesteRegelverksreferanseforslagTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var oppdatert = await tjeneste.AvvisAsync(id, bruker.Navn, ct);
            return oppdatert is null ? Results.NotFound(new { feil = $"Ingen forslag med id '{id}'." }) : Results.Ok(new { oppdatert.Id, oppdatert.Status });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("AvvisTjenesteRegelverksreferanseforslag");

// ---------- Handlinger (2026-08-20) — konkrete handlinger tilknyttet en Rettighet ----------

app.MapGet("/api/handlinger", async (HandlingregisterTjeneste register, CancellationToken ct) =>
        Results.Ok((await register.ListerAlleAsync(ct)).Select(HandlingMedTjenesteDto.FraRad)))
    .WithOpenApi()
    .WithName("HentAlleHandlinger")
    .WithSummary("Lister ALLE handlinger tvers av ALLE tjenester/rettigheter (toppnivå-siden /handlinger), " +
        "med eiende tjenestes tittel og virksomhetId i samme svar — ETT kall, ikke N (ett per tjeneste). " +
        "Åpen lesing, samme holdning som GET /api/tjenester/{id}/handlinger.");

tjenester.MapGet("/{id:guid}/handlinger", async (Guid id, HandlingTjenesteregisterTjeneste koblinger, CancellationToken ct) =>
        Results.Ok((await koblinger.HentForTjenesteAsync(id, ct)).Select(HandlingDto.FraEntitet)))
    .WithName("HentHandlinger")
    .WithSummary("Lister handlingene tilknyttet en rettighet (tjeneste) — unionen av de den EIER og de den er " +
        "sekundært KOBLET til (2026-08-27, se HandlingTjenesteEntitet). Åpen lesing, samme holdning som GET /api/tjenester/{id}.");

tjenester.MapGet("/handlinger/register", async (string? sok, HttpRequest request, HandlingTjenesteregisterTjeneste koblinger, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        var treff = await koblinger.SokRegisterAsync(bruker.VirksomhetId, sok ?? "", ct);
        return Results.Ok(treff.Select(HandlingDto.FraEntitet));
    })
    .WithName("SokHandlingRegister")
    .WithSummary("Søker blant EGEN virksomhets handlinger (uansett hvilken tjeneste de er eid av) — kandidatlisten " +
        "for «koble eksisterende handling». IKKE åpen tvers av virksomheter, se HandlingTjenesteregisterTjeneste.");

tjenester.MapPost("/{id:guid}/handlinger/koble", async (Guid id, HttpRequest request, KobleHandlingRequest body, HandlingTjenesteregisterTjeneste koblinger, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var kobling = await koblinger.KobleAsync(id, bruker.VirksomhetId, body.HandlingId, ct);
            return Results.Created($"/api/tjenester/handlinger/koblinger/{kobling.Id}", HandlingTjenesteDto.FraEntitet(kobling));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KobleHandlingTilTjeneste")
    .WithSummary("Kobler en EKSISTERENDE handling (som virksomheten selv eier) sekundært til denne tjenesten — " +
        "eierskapet (HandlingEntitet.TjenesteId) endres ikke.");

tjenester.MapDelete("/handlinger/koblinger/{koblingId:guid}", async (Guid koblingId, HttpRequest request, HandlingTjenesteregisterTjeneste koblinger, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        return await koblinger.FjernKoblingAsync(koblingId, bruker.VirksomhetId, ct)
            ? Results.NoContent()
            : Results.NotFound(new { feil = $"Ingen kobling med id '{koblingId}'." });
    })
    .WithName("FjernHandlingTjenesteKobling")
    .WithSummary("Fjerner KUN koblingsraden — selve handlingen (og eierskapet) er urørt.");

tjenester.MapPost("/{id:guid}/handlinger", async (Guid id, HttpRequest request, HandlingRequest body, HandlingregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var h = await register.OpprettAsync(
                bruker.VirksomhetId, id, body.Navn, body.Handlingstype, body.Bruksomraade, body.UtfortAv,
                body.Kanaler, body.Behandlingstid, body.Kostnad, body.Vedlegg, body.Veiledningstekst, body.Arsaker,
                body.Resultat, body.Merknad, bruker.Navn, ct);
            return Results.Created($"/api/tjenester/handlinger/{h.Id}", HandlingDto.FraEntitet(h));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OpprettHandling")
    .WithSummary("Oppretter en ny handling under en rettighet (tjeneste).");

tjenester.MapGet("/handlinger/{handlingId:guid}", async (Guid handlingId, HandlingregisterTjeneste register, CancellationToken ct) =>
    {
        var h = await register.FinnAsync(handlingId, ct);
        return h is null ? Results.NotFound(new { feil = $"Ingen handling med id '{handlingId}'." }) : Results.Ok(HandlingDto.FraEntitet(h));
    })
    .WithName("HentHandling")
    .WithSummary("Henter én handling.");

tjenester.MapGet("/handlinger/{handlingId:guid}/regelverksreferanser", async (Guid handlingId, RegelIdeDbContext db, CancellationToken ct) =>
        Results.Ok(await db.HandlingRegelverksreferanser.Where(r => r.HandlingId == handlingId)
            .Select(r => HandlingRegelverksreferanseDto.FraEntitet(r)).ToListAsync(ct)))
    .WithName("HentHandlingRegelverksreferanser")
    .WithSummary("Lister handlingens regelverksreferanser (2026-08-22, se OppgaveregisterHandlingSeed) — samme rolle " +
        "for en Handling som GET /api/tjenester/{id}/regelverksreferanser har for en Tjeneste. Åpen lesing.");

// ---------- Handling-regelverksreferanseforslag (issue #290) — KI-assistert oppgradering av ----------
// dokumentnivå-koblinger (OppgaveregisterHandlingSeed) til paragrafnivå, for fritekst-henvisninger som
// var for komplekse for seedens egen enkle regex. Se HandlingRegelverksreferanseforslagTjeneste sin
// klassekommentar for hele resonnementet, inkl. hvorfor dette ALDRI kjører for RettskildematcherIkkeFunnet.

tjenester.MapGet("/handlinger/regelverksreferanse-forslag", async (string? status, HttpRequest request,
        HandlingRegelverksreferanseforslagTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var effektivStatus = string.IsNullOrEmpty(status) ? "Venter" : status;
        var statusFilter = effektivStatus == "Alle" ? null : effektivStatus;
        var rader = await tjeneste.ListerMedHandlingAsync(bruker.VirksomhetId, statusFilter, ct);
        return Results.Ok(rader.Select(r => HandlingRegelverksreferanseForslagDto.FraEntitet(r.Forslag, r.Handling, r.TjenesteTittel)));
    })
    .WithName("HentHandlingRegelverksreferanseForslag")
    .WithSummary("Kandidatkø (egen virksomhet) for KI-foreslåtte paragrafnivå-oppgraderinger av Handling-" +
        "regelverksreferanser (issue #290). status utelatt = kun 'Venter'; status='Alle' = ingen statusfilter.");

tjenester.MapPost("/handlinger/regelverksreferanse-forslag/kjor", async (HttpRequest request, KjorHandlingRegelverksreferanseforslagRequest body,
        HandlingRegelverksreferanseforslagTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var resultat = await tjeneste.KjorForslagAsync(bruker.VirksomhetId, body.RettskildeIder, bruker.Navn, ct);
            return Results.Ok(KjorHandlingRegelverksreferanseforslagResponsDto.FraResultat(resultat));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KjorHandlingRegelverksreferanseforslag")
    .WithSummary("Kjører «Foreslå paragrafnivå»-agenten for egen virksomhets Handling-regelverksreferanser " +
        "som fortsatt står på dokumentnivå (rettskilden importert, men fritekst-henvisningen for kompleks " +
        "for OppgaveregisterHandlingSeed sin egen regex). Idempotent.");

tjenester.MapPost("/handlinger/regelverksreferanse-forslag/{id:guid}/godkjenn", async (Guid id, HttpRequest request,
        HandlingRegelverksreferanseforslagTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var oppdatert = await tjeneste.GodkjennAsync(id, bruker.Navn, ct);
            return oppdatert is null ? Results.NotFound(new { feil = $"Ingen forslag med id '{id}'." }) : Results.Ok(new { oppdatert.Id, oppdatert.Status });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("GodkjennHandlingRegelverksreferanseforslag")
    .WithSummary("Bekrefter forslaget — oppgraderer den eksisterende HandlingRegelverksreferanseEntitet-raden " +
        "til paragrafnivå via HandlingregisterTjeneste.OppgraderRegelverksreferanseTilParagrafAsync.");

tjenester.MapPost("/handlinger/regelverksreferanse-forslag/{id:guid}/avvis", async (Guid id, HttpRequest request,
        HandlingRegelverksreferanseforslagTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var oppdatert = await tjeneste.AvvisAsync(id, bruker.Navn, ct);
            return oppdatert is null ? Results.NotFound(new { feil = $"Ingen forslag med id '{id}'." }) : Results.Ok(new { oppdatert.Id, oppdatert.Status });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("AvvisHandlingRegelverksreferanseforslag");

tjenester.MapPut("/handlinger/{handlingId:guid}", async (Guid handlingId, HttpRequest request, HandlingRequest body, HandlingregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var h = await register.OppdaterAsync(
                handlingId, bruker.VirksomhetId, body.Navn, body.Handlingstype, body.Bruksomraade, body.UtfortAv,
                body.Kanaler, body.Behandlingstid, body.Kostnad, body.Vedlegg, body.Veiledningstekst, body.Arsaker,
                body.Resultat, body.Merknad, bruker.Navn, ct);
            return h is null ? Results.NotFound(new { feil = $"Ingen handling med id '{handlingId}'." }) : Results.Ok(HandlingDto.FraEntitet(h));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OppdaterHandling")
    .WithSummary("Oppdaterer en handling.");

tjenester.MapDelete("/handlinger/{handlingId:guid}", async (Guid handlingId, HttpRequest request, HandlingregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        return await register.SlettAsync(handlingId, bruker.VirksomhetId, ct)
            ? Results.NoContent()
            : Results.NotFound(new { feil = $"Ingen handling med id '{handlingId}'." });
    })
    .WithName("SlettHandling")
    .WithSummary("Sletter en handling.");

tjenester.MapPost("/handlinger/{handlingId:guid}/status", async (Guid handlingId, HttpRequest request, SettStatusRequest body, HandlingregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var h = await register.SettStatusAsync(handlingId, bruker.VirksomhetId, body.Status, bruker.Navn, ct);
            return h is null ? Results.NotFound(new { feil = $"Ingen handling med id '{handlingId}'." }) : Results.Ok(HandlingDto.FraEntitet(h));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("SettHandlingStatus")
    .WithSummary("Endrer status på en handling.");

tjenester.MapPost("/handlinger/{handlingId:guid}/rotnode", async (Guid handlingId, HttpRequest request, SettRotnodeRequest body, HandlingregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var h = await register.SettRotnodeAsync(handlingId, bruker.VirksomhetId, body.RegelnodeId, ct);
            return h is null ? Results.NotFound(new { feil = $"Ingen handling med id '{handlingId}'." }) : Results.Ok(HandlingDto.FraEntitet(h));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("SettHandlingRotnode")
    .WithSummary("Kobler handlingen til en EGEN rotnode i vilkårstreet — overstyrer rettighetens for denne ene handlingens saksbehandling.");

tjenester.MapPost("/handlinger/{handlingId:guid}/flytt-til-tjeneste", async (Guid handlingId, HttpRequest request, FlyttHandlingRequest body, HandlingregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var h = await register.FlyttTilTjenesteAsync(handlingId, bruker.VirksomhetId, body.TjenesteId, bruker.Navn, ct);
            return h is null ? Results.NotFound(new { feil = $"Ingen handling med id '{handlingId}'." }) : Results.Ok(HandlingDto.FraEntitet(h));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("FlyttHandlingTilTjeneste")
    .WithSummary("Flytter handlingen til en ANNEN tjeneste hos SAMME virksomhet — typisk for å flytte den bort fra " +
        "Oppgaveregister-seedens grove samle-plassholder ('Oppgaveregisteret — X') til en reell, redigert tjeneste.");

// ---------- «Identifiser tjenester» (byggesteg 5 runde 1, docs/06-veikart.md) — stub-KI ----------

tjenester.MapGet("/forslag", async (HttpRequest request, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return Results.BadRequest(new { feil = $"Mangler eller ukjent {GjeldendeBrukerTjeneste.HeaderNavn}-header." });
        }
        // (2026-08-28, import-wizard-runden) Utvidet fra kun "foreslatt_av_ai" til ÅOGSÅ vise
        // "foreslatt_av_annen_virksomhet" (tverr-virksomhet import-forslag) — samme kø, samme
        // Avvis/Rediger/Godkjenn-handlinger uansett kilde, se TjenesteforslagDto.
        var forslag = await db.Tjenester
            .Where(t => t.VirksomhetId == bruker.VirksomhetId && t.Entitetsstatus == "gjeldende"
                        && (t.Status == "foreslatt_av_ai" || t.Status == "foreslatt_av_annen_virksomhet"))
            .OrderByDescending(t => t.OpprettetTidspunkt)
            .ToListAsync(ct);
        var resultat = new List<TjenesteforslagDto>();
        foreach (var t in forslag)
        {
            var proveniens = await db.Proveniens
                .Where(p => p.EntitetType == "tjeneste" && p.EntitetId == t.Id
                            && (p.Handling == "foreslatt_av_ai" || p.Handling == "foreslatt_av_annen_virksomhet"))
                .OrderByDescending(p => p.Dato)
                .FirstOrDefaultAsync(ct);
            string? foreslattAvVirksomhetNavn = null;
            if (proveniens?.ForeslattAvVirksomhetId is { } forslagFraId)
            {
                foreslattAvVirksomhetNavn = await db.Virksomheter
                    .Where(v => v.Id == forslagFraId).Select(v => v.Navn).FirstOrDefaultAsync(ct);
            }
            resultat.Add(new TjenesteforslagDto(
                TjenesteDto.FraEntitet(t), proveniens?.AiForslagVersjon, proveniens?.Dato ?? t.OpprettetTidspunkt,
                proveniens?.KildeReferanserJson, foreslattAvVirksomhetNavn));
        }
        return Results.Ok(resultat);
    })
    .WithName("HentTjenesteforslagKo")
    .WithSummary("Lister ventende forslag til nye tjenester — KI-forslag (foreslatt_av_ai) OG " +
        "tverr-virksomhet import-forslag (foreslatt_av_annen_virksomhet), se TjenesteforslagDto.");

tjenester.MapGet("/foreslatt-av-meg", async (HttpRequest request, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return Results.BadRequest(new { feil = $"Mangler eller ukjent {GjeldendeBrukerTjeneste.HeaderNavn}-header." });
        }
        // Motstykket til "/forslag" over — tjenester DENNE virksomheten selv har foreslått til en
        // ANNEN (mål-)virksomhet, og som fortsatt står ubehandlet der. Lar importøren selv rydde opp
        // via SlettForslagAsync uten å måtte logge inn som mål-virksomheten.
        var mineForslag = await (
            from t in db.Tjenester
            join p in db.Proveniens on t.Id equals p.EntitetId
            where t.Entitetsstatus == "gjeldende" && t.Status == "foreslatt_av_annen_virksomhet"
                  && p.EntitetType == "tjeneste" && p.Handling == "foreslatt_av_annen_virksomhet"
                  && p.ForeslattAvVirksomhetId == bruker.VirksomhetId
            orderby p.Dato descending
            select new { Tjeneste = t, p.Dato }
        ).ToListAsync(ct);
        var resultat = new List<MittForslagDto>();
        foreach (var rad in mineForslag)
        {
            var malVirksomhetNavn = await db.Virksomheter
                .Where(v => v.Id == rad.Tjeneste.VirksomhetId).Select(v => v.Navn).FirstAsync(ct);
            resultat.Add(new MittForslagDto(TjenesteDto.FraEntitet(rad.Tjeneste), rad.Dato, malVirksomhetNavn));
        }
        return Results.Ok(resultat);
    })
    .WithName("HentMineForslagTilAndreVirksomheter")
    .WithSummary(
        "Lister tjenester DENNE virksomheten selv har foreslått til en ANNEN (mål-)virksomhet, og som " +
        "fortsatt står ubehandlet der — motstykket til /forslag, som kun viser det egen virksomhet EIER.");

// [Ny] Massehandling på tjenesteforslag (store test-import-/-sveip-mengder gjør enkeltrad-behandling
// upraktisk, se docs/13-backlog.md-ekvivalent begrunnelse for /api/virksomhet-kandidater/*-batch) —
// godkjenn/avvis går via SAMME TjenesteregisterTjeneste.SettStatusAsync som enkeltrad-endepunktet over
// («/{id}/status»), slett-batch via samme SlettForslagAsync som «DELETE /{id}/forslag». Ingen egen
// forretningslogikk her utover selve løkka + per-rad-feilhåndtering.

tjenester.MapPost("/forslag/godkjenn-batch", async (HttpRequest request, TjenesteforslagBatchRequest body,
        TjenesteregisterTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var rader = new List<TjenesteforslagBatchRadDto>();
        foreach (var id in body.Ider)
        {
            try
            {
                // GodkjentAv=bruker.Navn (samme som enkeltrad-«Godkjenn og legg til»-knappen i
                // TjenesteforslagKo.tsx sender via gjeldendeBruker) — batchen trenger ikke et eget
                // felt for dette siden det uansett alltid er den innloggede brukeren selv som godkjenner.
                var oppdatert = await tjeneste.SettStatusAsync(id, bruker.VirksomhetId, "validert", bruker.Navn, ct, bruker.Navn);
                rader.Add(oppdatert is null
                    ? new TjenesteforslagBatchRadDto(id, false, $"Ingen tjenesteforslag med id '{id}'.", null)
                    : new TjenesteforslagBatchRadDto(id, true, null, TjenesteDto.FraEntitet(oppdatert)));
            }
            catch (ArgumentException ex)
            {
                rader.Add(new TjenesteforslagBatchRadDto(id, false, ex.Message, null));
            }
        }
        return Results.Ok(new TjenesteforslagBatchResultatDto(rader));
    })
    .WithName("GodkjennTjenesteforslagBatch")
    .WithSummary("Massegodkjenning av ventende tjenesteforslag — server-side batch med per-rad-feilhåndtering, " +
        "samme mønster som /api/virksomhet-kandidater/godkjenn-batch. Kun EGEN virksomhets forslag treffes " +
        "(SettStatusAsync sin eierskapssjekk uendret) — en id utenfor egen virksomhet rapporteres som feilet rad.");

tjenester.MapPost("/forslag/avvis-batch", async (HttpRequest request, TjenesteforslagBatchRequest body,
        TjenesteregisterTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var rader = new List<TjenesteforslagBatchRadDto>();
        foreach (var id in body.Ider)
        {
            try
            {
                var oppdatert = await tjeneste.SettStatusAsync(id, bruker.VirksomhetId, "utkast", bruker.Navn, ct);
                rader.Add(oppdatert is null
                    ? new TjenesteforslagBatchRadDto(id, false, $"Ingen tjenesteforslag med id '{id}'.", null)
                    : new TjenesteforslagBatchRadDto(id, true, null, TjenesteDto.FraEntitet(oppdatert)));
            }
            catch (ArgumentException ex)
            {
                rader.Add(new TjenesteforslagBatchRadDto(id, false, ex.Message, null));
            }
        }
        return Results.Ok(new TjenesteforslagBatchResultatDto(rader));
    })
    .WithName("AvvisTjenesteforslagBatch")
    .WithSummary("Masseavvisning — tilbakestiller status til 'utkast' (IKKE sletting, samme som enkeltrad-" +
        "«Avvis»-knappen i TjenesteforslagKo.tsx) — server-side batch med per-rad-feilhåndtering.");

tjenester.MapPost("/forslag/slett-batch", async (HttpRequest request, TjenesteforslagBatchRequest body,
        TjenesteregisterTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var rader = new List<TjenesteforslagSlettBatchRadDto>();
        foreach (var id in body.Ider)
        {
            try
            {
                var slettet = await tjeneste.SlettForslagAsync(id, bruker.VirksomhetId, ct);
                rader.Add(slettet
                    ? new TjenesteforslagSlettBatchRadDto(id, true, null)
                    : new TjenesteforslagSlettBatchRadDto(id, false, $"Ingen tjenesteforslag med id '{id}'."));
            }
            catch (ArgumentException ex)
            {
                rader.Add(new TjenesteforslagSlettBatchRadDto(id, false, ex.Message));
            }
        }
        return Results.Ok(new TjenesteforslagSlettBatchResultatDto(rader));
    })
    .WithName("SlettTjenesteforslagBatch")
    .WithSummary("Massesletting av UBEHANDLEDE forslag (foreslatt_av_ai/foreslatt_av_annen_virksomhet) — " +
        "dekker BÅDE «Ventende forslag»-tabellens enkeltrad-Slett-knapp OG «Mine forslag til andre " +
        "virksomheter»-seksjonens Slett-knapp (samme SlettForslagAsync-tilgangsregel: eier ELLER opprinnelig " +
        "foreslagsstiller — se den metodens egen kommentar for hvorfor).");

tjenester.MapPost("/forslag/kjor", async (HttpRequest request, KjorForslagRequest body, TjenesteforslagTjeneste forslagstjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return Results.BadRequest(new { feil = $"Mangler eller ukjent {GjeldendeBrukerTjeneste.HeaderNavn}-header." });
        }
        try
        {
            // Omfang (handlingsforslag-ki-omfang-runden) — "tjeneste" (default, uendret oppførsel) eller
            // "full" (Tjeneste + Handlinger i samme kall). "handling" hører til det EGNE endepunktet
            // POST /api/tjenester/{id}/handlinger/forslag/kjor — det krever en eksisterende tjeneste
            // (ruteparameteret der), noe dette endepunktet ikke har. Ingen gjettet fallback for et
            // ukjent/feil omfang her heller.
            switch (body.Omfang)
            {
                case "tjeneste":
                    {
                        var resultat = await forslagstjeneste.KjorForslagAsync(bruker.VirksomhetId, body.RettskildeIder, bruker.Navn, ct);
                        return Results.Ok(new KjorForslagResponsDto<TjenesteDto>(
                            resultat.Opprettede.Select(TjenesteDto.FraEntitet).ToList(), resultat.InputTokens, resultat.OutputTokens, resultat.Melding));
                    }
                case "full":
                    {
                        var resultat = await forslagstjeneste.KjorFullForslagAsync(bruker.VirksomhetId, body.RettskildeIder, bruker.Navn, ct);
                        return Results.Ok(new KjorForslagResponsDto<TjenesteMedHandlingerDto>(
                            resultat.Opprettede.Select(TjenesteMedHandlingerDto.FraResultat).ToList(), resultat.InputTokens, resultat.OutputTokens, resultat.Melding));
                    }
                case "handling":
                    return Results.BadRequest(new { feil = "Omfang 'handling' krever en eksisterende tjeneste — bruk POST /api/tjenester/{id}/handlinger/forslag/kjor i stedet." });
                default:
                    return Results.BadRequest(new { feil = $"Ukjent omfang '{body.Omfang}'. Gyldige verdier her: tjeneste, full." });
            }
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KjorTjenesteforslag")
    .WithSummary("Kjører «Identifiser tjenester»-agenten mot valgte rettskilder + kunnskapsbibliotek. " +
        "Omfang 'tjeneste' (default) eller 'full' (Tjeneste + Handlinger i samme kall) — se KjorForslagRequest.Omfang.");

// «Foreslå handlinger» (handlingsforslag-ki-omfang-runden) — omfang "handling": Handlinger for ÉN
// EKSISTERENDE tjeneste ({id} i ruten), typisk for å dele opp/berike handlingene under en av
// Oppgaveregisterets grove "Oppgaveregisteret — X"-samletjenester (se OppgaveregisterHandlingSeed).
tjenester.MapPost("/{id:guid}/handlinger/forslag/kjor", async (Guid id, HttpRequest request, KjorHandlingsforslagRequest body, HandlingsforslagTjeneste forslagstjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return Results.BadRequest(new { feil = $"Mangler eller ukjent {GjeldendeBrukerTjeneste.HeaderNavn}-header." });
        }
        try
        {
            var resultat = await forslagstjeneste.KjorForslagAsync(bruker.VirksomhetId, id, body.RettskildeIder, bruker.Navn, ct);
            return Results.Ok(new KjorForslagResponsDto<HandlingDto>(
                resultat.Opprettede.Select(HandlingDto.FraEntitet).ToList(), resultat.InputTokens, resultat.OutputTokens, resultat.Melding));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KjorHandlingsforslag")
    .WithSummary("Kjører «Foreslå handlinger»-agenten (omfang 'handling') mot valgte rettskilder for ÉN eksisterende tjeneste.");

// Byggesteg 5 runde 4 (RAG-spike) — RÅ SAMMENLIGNING mot endepunktet over, ikke en erstatning. Ingen
// frontend-kobling denne runden (se docs/13-backlog.md §2.2) — kun til manuell/skriptet sammenligning
// av tokens+forslag mellom dump-alt (over) og RAG (her) på samme testcase.
tjenester.MapPost("/forslag/kjor-rag", async (HttpRequest request, KjorForslagMedRagRequest body, TjenesteforslagTjeneste forslagstjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return Results.BadRequest(new { feil = $"Mangler eller ukjent {GjeldendeBrukerTjeneste.HeaderNavn}-header." });
        }
        try
        {
            var resultat = await forslagstjeneste.KjorForslagMedRagAsync(bruker.VirksomhetId, body.RettskildeIder, body.AntallNoder, bruker.Navn, ct);
            return Results.Ok(new KjorForslagResponsDto<TjenesteDto>(
                resultat.Opprettede.Select(TjenesteDto.FraEntitet).ToList(), resultat.InputTokens, resultat.OutputTokens, resultat.Melding));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KjorTjenesteforslagMedRag")
    .WithSummary("RAG-spike (byggesteg 5 runde 4) — samme agent som /forslag/kjor, men henter kun de K mest like rettskilde-nodene i stedet for å dumpe alt. Rå sammenligning, ikke en erstatning.");

// ---------- Import-wizard (2026-08-28) — modelleksport-JSON → ekte tjenester/handlinger ----------
// Se docs/21-feltmapping-eksterne-kilder.md for mapping-reglene (navn→virksomhet, lov-tekst→
// rettskilde, mal_navn→ekte/batch-intern tjeneste-id) og docs/23 §6 for hvorfor dette IKKE er en
// generell/automatisk importer — wizarden på frontend har allerede løst alle FK-er (rettskilde-node,
// evt. eksisterende tjeneste å koble til i stedet) FØR dette kalles. Ett kall pr. rettighet.

var import = app.MapGroup("/api/import").WithOpenApi();

import.MapPost("/{malVirksomhetId:guid}/rettigheter", async (
        Guid malVirksomhetId, HttpRequest request, ImportRettighetRequest body,
        TjenesteregisterTjeneste tjenesteregister, HandlingregisterTjeneste handlingregister,
        RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        if (!await db.Virksomheter.AnyAsync(v => v.Id == malVirksomhetId, ct))
        {
            return Results.BadRequest(new { feil = $"Fant ingen virksomhet med id '{malVirksomhetId}'. Ingen gjettet fallback." });
        }

        // [Ny, 2026-08-28, bulk-import-runden] Hele rettigheten (tjeneste + handlinger +
        // regelverksreferanser) skrives i ÉN ambient transaksjon — hver av de underliggende
        // register-metodene kaller sin egen `SaveChangesAsync`, så uten dette lot en ArgumentException
        // fra f.eks. en ukjent `Handlingstype` midt i handling-løkken en ALLEREDE COMMITTET tjeneste
        // stå igjen løs i databasen samtidig som endepunktet rapporterte HELE forespørselen som feilet
        // (400) — reproduserbart, oppdaget under live-verifisering av bulk-importen (69
        // rettigheter/89 handlinger-scenarioet). En rad som feiler skal feile ATOMISK, ellers hoper
        // det seg opp foreldreløse tjenester ved retry av en stor batch.
        await using var transaksjon = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var t = body.Tjeneste;
            TjenesteEntitet tjeneste;
            if (malVirksomhetId == bruker.VirksomhetId)
            {
                // Egen virksomhet importerer til seg selv — vanlig opprettelse, ingen forslagsstatus.
                tjeneste = await tjenesteregister.OpprettAsync(
                    bruker.VirksomhetId, t.Tittel, t.Beskrivelse, t.KompetentMyndighet, t.Output, t.Tjenestetype,
                    t.Malgruppe, t.Kanaler, t.Kostnad, t.Behandlingstid, t.Kontaktpunkt, t.KonsekvensVedBrudd,
                    t.Sprak, bruker.Navn, ct, t.Livshendelser, t.LosKlassifisering, t.Tjenesteomrade, t.Type,
                    t.Formal, t.Innhold, t.EgneInnholdselementer);
            }
            else
            {
                tjeneste = await tjenesteregister.OpprettForslagFraAnnenVirksomhetAsync(
                    malVirksomhetId, bruker.VirksomhetId, t.Tittel, t.KompetentMyndighet, t.Malgruppe,
                    t.KonsekvensVedBrudd, bruker.Navn, ct, t.Livshendelser, t.LosKlassifisering, t.Tjenesteomrade,
                    t.Type, t.Formal, t.Innhold, t.EgneInnholdselementer,
                    beskrivelse: t.Beskrivelse, output: t.Output, tjenestetype: t.Tjenestetype, kanaler: t.Kanaler,
                    kostnad: t.Kostnad, behandlingstid: t.Behandlingstid, kontaktpunkt: t.Kontaktpunkt, sprak: t.Sprak);
            }

            foreach (var h in body.Handlinger)
            {
                if (malVirksomhetId == bruker.VirksomhetId)
                {
                    await handlingregister.OpprettAsync(
                        bruker.VirksomhetId, tjeneste.Id, h.Navn, h.Handlingstype, h.Bruksomraade, h.UtfortAv,
                        h.Kanaler, h.Behandlingstid, h.Kostnad, h.Vedlegg, h.Veiledningstekst, h.Arsaker,
                        h.Resultat, h.Merknad, bruker.Navn, ct);
                }
                else
                {
                    await handlingregister.OpprettForslagFraAnnenVirksomhetAsync(
                        malVirksomhetId, tjeneste.Id, h.Navn, h.Handlingstype, h.Bruksomraade, h.UtfortAv,
                        h.Kanaler, h.Behandlingstid, h.Kostnad, h.Vedlegg, h.Veiledningstekst, h.Arsaker,
                        h.Resultat, h.Merknad, bruker.Navn, bruker.VirksomhetId, ct);
                }
            }

            foreach (var r in body.Regelverksreferanser)
            {
                await tjenesteregister.KobleRegelverksreferanseAsync(tjeneste.Id, r.TilRettskildeId, r.TilEid, ct, r.Felt);
            }

            await transaksjon.CommitAsync(ct);
            return Results.Created($"/api/tjenester/{tjeneste.Id}", TjenesteDto.FraEntitet(tjeneste));
        }
        catch (ArgumentException ex)
        {
            await transaksjon.RollbackAsync(ct);
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("ImporterRettighet")
    .WithSummary(
        "Oppretter ÉN rettighet (+ dens handlinger + regelverksreferanser) fra en modelleksport-JSON, " +
        "allerede menneske-bekreftet av import-wizarden. Hvis malVirksomhetId er en ANNEN virksomhet " +
        "enn den innloggede brukerens egen, lander den som et forslag (foreslatt_av_annen_virksomhet) " +
        "i MÅL-virksomhetens forslagskø i stedet for å bli gjeldende innhold direkte.");

// ---------- Kunnskapsbibliotek (byggesteg 5 runde 1, docs/06-veikart.md) — krever X-Bruker-Id, ----------
// ---------- alltid virksomhetens eget arbeidsprodukt, kun brukt av «Identifiser tjenester». ----------

var kunnskapsbibliotek = app.MapGroup("/api/kunnskapsbibliotek").WithOpenApi();

kunnskapsbibliotek.MapGet("/lenker", async (HttpRequest request, KunnskapsbibliotekTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return Results.BadRequest(new { feil = $"Mangler eller ukjent {GjeldendeBrukerTjeneste.HeaderNavn}-header." });
        }
        var liste = await tjeneste.ListerForVirksomhetAsync(bruker.VirksomhetId, ct);
        return Results.Ok(liste.Select(KunnskapsbibliotekLenkeDto.FraEntitet));
    })
    .WithName("HentKunnskapsbibliotekLenker")
    .WithSummary("Lister virksomhetens kunnskapsbibliotek-lenker.");

kunnskapsbibliotek.MapPost("/lenker", async (HttpRequest request, LeggTilLenkeRequest body, KunnskapsbibliotekTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return Results.BadRequest(new { feil = $"Mangler eller ukjent {GjeldendeBrukerTjeneste.HeaderNavn}-header." });
        }
        try
        {
            var lenke = await tjeneste.LeggTilLenkeAsync(bruker.VirksomhetId, body.Url, body.Beskrivelse, bruker.Navn, ct);
            return Results.Created($"/api/kunnskapsbibliotek/lenker/{lenke.Id}", KunnskapsbibliotekLenkeDto.FraEntitet(lenke));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("LeggTilKunnskapsbibliotekLenke")
    .WithSummary("Legger til en lenke i virksomhetens kunnskapsbibliotek.");

kunnskapsbibliotek.MapDelete("/lenker/{id:guid}", async (Guid id, KunnskapsbibliotekTjeneste tjeneste, CancellationToken ct) =>
        await tjeneste.SlettAsync(id, ct) ? Results.NoContent() : Results.NotFound(new { feil = $"Ingen kunnskapsbibliotek-lenke med id '{id}'." }))
    .WithName("SlettKunnskapsbibliotekLenke")
    .WithSummary("Fjerner en kunnskapsbibliotek-lenke.");

kunnskapsbibliotek.MapGet("/filer", async (HttpRequest request, KunnskapsbibliotekTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return Results.BadRequest(new { feil = $"Mangler eller ukjent {GjeldendeBrukerTjeneste.HeaderNavn}-header." });
        }
        var liste = await tjeneste.ListerFilerForVirksomhetAsync(bruker.VirksomhetId, ct);
        return Results.Ok(liste.Select(KunnskapsbibliotekFilDto.FraEntitet));
    })
    .WithName("HentKunnskapsbibliotekFiler")
    .WithSummary("Lister virksomhetens kunnskapsbibliotek-filer (uten rå fil-bytes).");

kunnskapsbibliotek.MapPost("/filer", async (HttpRequest request, IFormFile fil, KunnskapsbibliotekTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return Results.BadRequest(new { feil = $"Mangler eller ukjent {GjeldendeBrukerTjeneste.HeaderNavn}-header." });
        }

        using var minne = new MemoryStream();
        await fil.OpenReadStream().CopyToAsync(minne, ct);
        string? tittel = request.Form.TryGetValue("tittel", out var tittelVerdi) ? tittelVerdi.ToString() : null;

        try
        {
            var lagretFil = await tjeneste.LeggTilFilAsync(bruker.VirksomhetId, fil.FileName, minne.ToArray(), bruker.Navn, tittel, ct);
            return Results.Created($"/api/kunnskapsbibliotek/filer/{lagretFil.Id}", KunnskapsbibliotekFilDto.FraEntitet(lagretFil));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("LastOppKunnskapsbibliotekFil")
    .WithSummary("Laster opp en PDF/Word-fil til virksomhetens kunnskapsbibliotek — avvises hvis filen mangler tekstlag.")
    .DisableAntiforgery();

kunnskapsbibliotek.MapDelete("/filer/{id:guid}", async (Guid id, KunnskapsbibliotekTjeneste tjeneste, CancellationToken ct) =>
        await tjeneste.SlettFilAsync(id, ct) ? Results.NoContent() : Results.NotFound(new { feil = $"Ingen kunnskapsbibliotek-fil med id '{id}'." }))
    .WithName("SlettKunnskapsbibliotekFil")
    .WithSummary("Fjerner en kunnskapsbibliotek-fil.");

// ---------- Begrepsregister (SKOS, docs/03-domenemodell.md §1.3) — byggesteg 2 ----------

var begreper = app.MapGroup("/api/begreper").WithOpenApi();

begreper.MapGet("/", async (HttpRequest request, BegrepsregisterTjeneste begrepsregister,
        VirksomhetsbegrepTjeneste virksomhetsbegrepregister, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        // Egne fakta-/handlingsbegrep + ALLE delte virksomhets-/gruppebegrep (docs/20 §2.3/§2.4) —
        // uten det siste er de INVISIBLE i tagg-picker-en (se VirksomhetsbegrepTjeneste.AlleAsync).
        var egne = await begrepsregister.ListerForAsync(bruker.VirksomhetId, ct);
        var delte = await virksomhetsbegrepregister.AlleAsync(ct);
        return Results.Ok(egne.Concat(delte).Select(BegrepDto.FraEntitet));
    })
    .WithName("HentBegreper")
    .WithSummary("Lister virksomhetens egne begreper (produktkrav kap. 3.8) + alle delte virksomhets-/gruppebegrep (docs/20).");

// [Ny, begrepsregisteret på nettsiden, oppdraget 2026-12-24] Et eget leseendepunkt for eksporten, så GET /api/begreper (taggvelgeren) er
// uendret. Med utkastene fra definisjonsbestemmelsene (forekomst:M1/M11), status, oppdagelseskilde, eier, hjemmel og antall tagger. Bare lesing.
begreper.MapGet("/register", async (string? eier, BegrepsregisterLeseTjeneste tjeneste, CancellationToken ct) =>
    {
        if (!TolkEier(eier, out var eierId)) return Results.BadRequest(new { feil = $"Ugyldig eier '{eier}'. Bruk en id eller «ingen»." });
        return Results.Ok((await tjeneste.AlleAsync(eierId, ct)).Select(BegrepsregisterRadDto.Fra));
    })
    .WithName("HentBegrepsregisteret")
    .WithSummary("Hele begrepsregisteret for eksport, også utkastene fra definisjonsbestemmelsene, uten aktørnavneformer og avviste. Med " +
        "visningsstatus, eier, rettskilde, antall delte tagger og målt presisjon. ?eier=<id> eller ?eier=ingen avgrenser.");

begreper.MapGet("/register/tagget-i", async (string? eier, BegrepsregisterLeseTjeneste tjeneste, CancellationToken ct) =>
    {
        if (!TolkEier(eier, out var eierId)) return Results.BadRequest(new { feil = $"Ugyldig eier '{eier}'. Bruk en id eller «ingen»." });
        return Results.Ok(await tjeneste.TaggetIAsync(eierId, ct));
    })
    .WithName("HentBegrepsregisteretTaggetI")
    .WithSummary("Hvor begrepene i registeret er tagget: per begrep rettskildene og leddene med antall delte tagger (fasit, mønster, KI, " +
        "forekomst). ?eier=<id> eller ?eier=ingen avgrenser.");

static bool TolkEier(string? eier, out Guid? eierId)
{
    eierId = null;
    if (string.IsNullOrWhiteSpace(eier)) return true;
    if (string.Equals(eier.Trim(), "ingen", StringComparison.OrdinalIgnoreCase)) { eierId = BegrepsregisterLeseTjeneste.UtenEier; return true; }
    if (Guid.TryParse(eier, out var id)) { eierId = id; return true; }
    return false;
}

begreper.MapGet("/{id:guid}", async (Guid id, BegrepsregisterTjeneste begrepsregister, CancellationToken ct) =>
    {
        var b = await begrepsregister.FinnAsync(id, ct);
        return b is null ? Results.NotFound(new { feil = $"Ingen begrep med id '{id}'." }) : Results.Ok(BegrepDto.FraEntitet(b));
    })
    .WithName("HentBegrep")
    .WithSummary("Henter ett begrep.");

begreper.MapPost("/", async (HttpRequest request, BegrepRequest body, BegrepsregisterTjeneste begrepsregister, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var b = await begrepsregister.OpprettAsync(bruker.VirksomhetId, body.Term, body.Definisjon, body.LovreferanseEid,
                body.GjelderFor, body.KodelisteReferanseId, body.SkosUrl, body.Begrepstype, bruker.Navn, ct);
            return Results.Created($"/api/begreper/{b.Id}", BegrepDto.FraEntitet(b));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OpprettBegrep")
    .WithSummary("Oppretter et nytt begrep (utkast).");

begreper.MapPut("/{id:guid}", async (Guid id, HttpRequest request, BegrepRequest body, BegrepsregisterTjeneste begrepsregister, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var b = await begrepsregister.OppdaterAsync(id, body.Term, body.Definisjon, body.LovreferanseEid,
                body.GjelderFor, body.KodelisteReferanseId, body.SkosUrl, body.Begrepstype, bruker.Navn, ct);
            return b is null ? Results.NotFound(new { feil = $"Ingen begrep med id '{id}'." }) : Results.Ok(BegrepDto.FraEntitet(b));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OppdaterBegrep")
    .WithSummary("Oppdaterer et begrep.");

begreper.MapPost("/{id:guid}/status", async (Guid id, HttpRequest request, SettStatusRequest body, BegrepsregisterTjeneste begrepsregister, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var b = await begrepsregister.SettStatusAsync(id, body.Status, bruker.Navn, ct, body.GodkjentAv);
            return b is null ? Results.NotFound(new { feil = $"Ingen begrep med id '{id}'." }) : Results.Ok(BegrepDto.FraEntitet(b));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("SettBegrepStatus")
    .WithSummary("Endrer status (§3.1 i domenemodellen).");

begreper.MapGet("/{id:guid}/brukt-i-rettskilder", async (Guid id, BegrepBruktIRettskilderTjeneste tjeneste, CancellationToken ct) =>
        Results.Ok((await tjeneste.FinnAsync(id, ct)).Select(BegrepBruktIRettskildeDto.FraTreff)))
    .WithName("HentBegrepBruktIRettskilder")
    .WithSummary("Ekte reverse-oppslag: rettskilde-noder som faktisk NEVNER begrepets Term (ordgrense-avgrenset, " +
                 $"case-insensitivt) i selve lovteksten — maks {BegrepBruktIRettskilderTjeneste.MaksAntallTreff} treff. " +
                 "IKKE det samme som Begrep.LovreferanseEid (én manuelt satt referanse) — se BegrepBruktIRettskilderTjeneste.");

// [FIKSET, navneform-kjede-runden, 2026-09-08] Kind var HARDKODET til "begrep", så endepunktet
// returnerte ALLTID tom liste for en NAVNEFORM (Begrepskategori='virksomhet') — og BegrepDetalj.tsx
// kaller det for hvert begrep, navneformer inkludert. Før denne runden var det uunngåelig: en
// virksomhet-taggs RefId var virksomhetens id, ikke navneformens, så ingen tagg kunne noensinne matche
// en navneform. Nå PEKER taggen på navneformen (se TekstTaggEntitet.RefId), og da er det riktige
// kind-et for en navneform 'virksomhet'. Slås opp fra begrepets egen kategori i stedet for å gjette:
// et vanlig fakta-/handlingsbegrep tagges fortsatt med 'begrep', et gruppebegrep likeså (docs/09 §16 —
// grupper har bevisst ingen egen kind).
begreper.MapGet("/{id:guid}/taggede-forekomster", async (Guid id, RegelIdeDbContext db, TekstTaggTjeneste tekstTaggTjeneste, CancellationToken ct) =>
    {
        var kategori = await db.Begreper.Where(b => b.Id == id).Select(b => b.Begrepskategori).FirstOrDefaultAsync(ct);
        var kind = kategori == "virksomhet" ? "virksomhet" : "begrep";
        return Results.Ok((await tekstTaggTjeneste.ListerForRefIdAsync(kind, id, ct)).Select(BegrepTaggetForekomstDto.FraTagg));
    })
    .WithName("HentBegrepTaggedeForekomster")
    .WithSummary("EKTE, taggkoblede forekomster av begrepet (TekstTaggEntitet.RefId == id) — strukturelle koblinger, " +
                 "IKKE et fulltekstsøk (se HentBegrepBruktIRettskilder for det). Tagg-kind velges fra begrepets " +
                 "kategori: 'virksomhet' for en navneform, ellers 'begrep'. Se " +
                 "BegrepsforekomstTjeneste.GodkjennAsync for hvordan disse opprettes automatisk for andre forekomster " +
                 "av samme term i definerende rettskilde ved godkjenning.");

// [Ny, #212, 2026-09-10] AC5 — «også definert i N andre rettskilder», lenke til hver paragraf.
begreper.MapGet("/{id:guid}/definisjonsrelasjoner", async (Guid id, RegelIdeDbContext db,
        BegrepDefinisjonRelasjonTjeneste relasjoner, CancellationToken ct) =>
    {
        var rader = await relasjoner.ListerRelasjonerForBegrepAsync(id, ct);
        var relaterteIder = rader.Select(r => r.TilBegrepId).ToList();
        var relaterte = await db.Begreper.Where(b => relaterteIder.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);
        return Results.Ok(rader
            .Where(r => relaterte.ContainsKey(r.TilBegrepId)) // ingen gjettet fallback hvis raden er slettet i mellomtiden
            .Select(r => BegrepDefinisjonRelasjonDto.FraEntitet(r, relaterte[r.TilBegrepId])));
    })
    .WithName("HentBegrepDefinisjonsrelasjoner")
    .WithSummary("Bekreftede «definert likt som»-relasjoner FRA dette begrepet — andre BegrepEntitet-rader " +
        "med (nesten) samme ordlyd i en ANNEN rettskilde, se issue #212. Ett begrep per forskrift, aldri slått sammen.");

// ---------- «Identifiser begrep» (byggesteg 5 runde 1, docs/06-veikart.md) — stub-KI ----------

begreper.MapGet("/forslag", async (HttpRequest request, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return Results.BadRequest(new { feil = $"Mangler eller ukjent {GjeldendeBrukerTjeneste.HeaderNavn}-header." });
        }
        var forslag = await db.Begreper
            .Where(b => b.VirksomhetId == bruker.VirksomhetId && b.Entitetsstatus == "gjeldende" && b.Status == "foreslatt_av_ai")
            .OrderByDescending(b => b.OpprettetTidspunkt)
            .ToListAsync(ct);
        var resultat = new List<BegrepsforslagDto>();
        foreach (var b in forslag)
        {
            var proveniens = await db.Proveniens
                .Where(p => p.EntitetType == "begrep" && p.EntitetId == b.Id && p.Handling == "foreslatt_av_ai")
                .OrderByDescending(p => p.Dato)
                .FirstOrDefaultAsync(ct);
            resultat.Add(new BegrepsforslagDto(BegrepDto.FraEntitet(b), proveniens?.AiForslagVersjon, proveniens?.Dato ?? b.OpprettetTidspunkt, proveniens?.KildeReferanserJson));
        }
        return Results.Ok(resultat);
    })
    .WithName("HentBegrepsforslagKo")
    .WithSummary("Lister ventende KI-forslag til nye begrep (foreslatt_av_ai).");

// [Ny] Massehandling på begrepsforslag — samme begrunnelse/mønster som tjenesteforslag-batchen over
// (godkjenn/avvis via SAMME BegrepsregisterTjeneste.SettStatusAsync som enkeltrad-endepunktet
// «/{id}/status»). Ingen egen «slett-batch» her — begrepsforslag har ikke noe «Slett»-enkeltrad-
// endepunkt i BegrepsforslagKo.tsx (kun Avvis/Rediger/Godkjenn), så det er intet å speile i batch heller.

// [Ny, issue #386] Et organ registrert som rolle-, klasse- eller gruppebegrep gjøres om til en aktør med navneformer. Bare etter en
// juristrunde (CLAUDE.md §23); ingenting slettes, og POST .../angre-omgjoring setter alt tilbake. Se OmgjoringTjeneste.
begreper.MapPost("/{id:guid}/omgjor-til-aktor", async (Guid id, HttpRequest request, OmgjorTilAktorRequest body, OmgjoringTjeneste omgjoring,
        RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var r = await omgjoring.OmgjorTilAktorAsync(id, body.TilSpesifikasjon(), bruker.Navn, ct);
            return Results.Ok(new OmgjoringResultatDto(r.BegrepId, VirksomhetDto.FraEntitet(r.Aktor), r.AktorVarNy,
                r.Navneformer.Select(BegrepDto.FraEntitet).ToList(), r.TaggerFlyttet, r.TaggerUtvidet, r.KanterFlyttet, r.Navnetreff,
                r.Aktortype?.Id));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OmgjorBegrepTilAktor")
    .WithSummary("Issue #386 — gjør et rolle-, klasse- eller gruppebegrep om til en aktør: navneformer og aktørtype som forslag, taggene og kantene flyttes med proveniens, begrepet settes som erstattet.");

begreper.MapPost("/{id:guid}/angre-omgjoring", async (Guid id, HttpRequest request, AvvisForslagRequest? body, OmgjoringTjeneste omgjoring,
        RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            return Results.Ok(await omgjoring.AngreAsync(id, body?.Begrunnelse, bruker.Navn, ct));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("AngreOmgjoring")
    .WithSummary("Issue #386 — setter en omgjøring tilbake: begrepet gjeldende, taggene og kantene tilbake, navneformene og aktørtypen avvist (ikke slettet).");

begreper.MapPost("/forslag/godkjenn-batch", async (HttpRequest request, BegrepsforslagBatchRequest body,
        BegrepsregisterTjeneste begrepsregister, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var rader = new List<BegrepsforslagBatchRadDto>();
        foreach (var id in body.Ider)
        {
            try
            {
                var oppdatert = await begrepsregister.SettStatusAsync(id, "validert", bruker.Navn, ct, bruker.Navn);
                rader.Add(oppdatert is null
                    ? new BegrepsforslagBatchRadDto(id, false, $"Ingen begrepsforslag med id '{id}'.", null)
                    : new BegrepsforslagBatchRadDto(id, true, null, BegrepDto.FraEntitet(oppdatert)));
            }
            catch (ArgumentException ex)
            {
                rader.Add(new BegrepsforslagBatchRadDto(id, false, ex.Message, null));
            }
        }
        return Results.Ok(new BegrepsforslagBatchResultatDto(rader));
    })
    .WithName("GodkjennBegrepsforslagBatch")
    .WithSummary("Massegodkjenning av ventende begrepsforslag — server-side batch med per-rad-feilhåndtering, " +
        "samme mønster som /api/virksomhet-kandidater/godkjenn-batch.");

begreper.MapPost("/forslag/avvis-batch", async (HttpRequest request, BegrepsforslagBatchRequest body,
        BegrepsregisterTjeneste begrepsregister, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var rader = new List<BegrepsforslagBatchRadDto>();
        foreach (var id in body.Ider)
        {
            try
            {
                var oppdatert = await begrepsregister.SettStatusAsync(id, "utkast", bruker.Navn, ct);
                rader.Add(oppdatert is null
                    ? new BegrepsforslagBatchRadDto(id, false, $"Ingen begrepsforslag med id '{id}'.", null)
                    : new BegrepsforslagBatchRadDto(id, true, null, BegrepDto.FraEntitet(oppdatert)));
            }
            catch (ArgumentException ex)
            {
                rader.Add(new BegrepsforslagBatchRadDto(id, false, ex.Message, null));
            }
        }
        return Results.Ok(new BegrepsforslagBatchResultatDto(rader));
    })
    .WithName("AvvisBegrepsforslagBatch")
    .WithSummary("Masseavvisning — tilbakestiller status til 'utkast', server-side batch med per-rad-feilhåndtering.");

begreper.MapPost("/forslag/kjor", async (HttpRequest request, KjorForslagRequest body, BegrepsforslagTjeneste forslagstjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return Results.BadRequest(new { feil = $"Mangler eller ukjent {GjeldendeBrukerTjeneste.HeaderNavn}-header." });
        }
        try
        {
            var resultat = await forslagstjeneste.KjorForslagAsync(bruker.VirksomhetId, body.RettskildeIder, bruker.Navn, ct);
            return Results.Ok(new KjorForslagResponsDto<BegrepDto>(
                resultat.Opprettede.Select(BegrepDto.FraEntitet).ToList(), resultat.InputTokens, resultat.OutputTokens, resultat.Melding));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KjorBegrepsforslag")
    .WithSummary("Kjører «Identifiser begrep»-agenten mot valgte rettskilder (byggesteg 5 runde 1, stub-KI).");

// ---------- Kodelisteregister / verdidomene (docs/03-domenemodell.md §1.4) — byggesteg 2 ----------
// ---------- Åpne data (som Rettskildebiblioteket) — ekstern-referanse-kodelister er delt/uten     ----------
// ---------- virksomhet og må kunne leses uten X-Bruker-Id.                                        ----------

var kodelister = app.MapGroup("/api/kodelister").WithOpenApi();

kodelister.MapGet("/", async (KodelisteregisterTjeneste kodelisteregister, CancellationToken ct) =>
        Results.Ok((await kodelisteregister.AlleAsync(ct)).Select(KodelisteDto.FraEntitet)))
    .WithName("HentKodelister")
    .WithSummary("Lister alle kodelister (produktkrav kap. 3.7) — juridisk/teknisk/ekstern-referanse.");

kodelister.MapGet("/{id:guid}", async (Guid id, KodelisteregisterTjeneste kodelisteregister, CancellationToken ct) =>
    {
        var k = await kodelisteregister.FinnAsync(id, ct);
        return k is null ? Results.NotFound(new { feil = $"Ingen kodeliste med id '{id}'." }) : Results.Ok(KodelisteDto.FraEntitet(k));
    })
    .WithName("HentKodeliste")
    .WithSummary("Henter én kodeliste, inkl. koder.");

kodelister.MapPost("/", async (HttpRequest request, KodelisteRequest body, KodelisteregisterTjeneste kodelisteregister, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var k = await kodelisteregister.OpprettAsync(body.VirksomhetId, body.Kode, body.Navn, body.Type,
                body.JuridiskGrunnlagEid, body.EksternKildeUri, body.EksternKildeVersjon, bruker.Navn, ct);
            return Results.Created($"/api/kodelister/{k.Id}", KodelisteDto.FraEntitet(k));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OpprettKodeliste")
    .WithSummary("Oppretter en ny kodeliste.");

kodelister.MapPost("/{id:guid}/koder", async (Guid id, LeggTilKodeRequest body, KodelisteregisterTjeneste kodelisteregister, CancellationToken ct) =>
    {
        try
        {
            var kode = await kodelisteregister.LeggTilKodeAsync(id, body.Kode, body.Term, body.Definisjon, body.GyldigFra, body.GyldigTil, ct);
            return kode is null
                ? Results.NotFound(new { feil = $"Ingen kodeliste med id '{id}'." })
                : Results.Created($"/api/kodelister/{id}", KodelisteKodeDto.FraEntitet(kode));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("LeggTilKodelisteKode")
    .WithSummary("Legger til en ny kode i en kodeliste (\"Ny kode\", produktkrav kap. 3.7).");

kodelister.MapDelete("/koder/{kodeId:guid}", async (Guid kodeId, KodelisteregisterTjeneste kodelisteregister, CancellationToken ct) =>
        await kodelisteregister.FjernKodeAsync(kodeId, ct) ? Results.NoContent() : Results.NotFound(new { feil = $"Ingen kode med id '{kodeId}'." }))
    .WithName("FjernKodelisteKode")
    .WithSummary("Fjerner en kode fra en kodeliste.");

kodelister.MapPost("/{id:guid}/status", async (Guid id, HttpRequest request, SettStatusRequest body, KodelisteregisterTjeneste kodelisteregister, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var k = await kodelisteregister.SettStatusAsync(id, body.Status, bruker.Navn, ct);
            return k is null ? Results.NotFound(new { feil = $"Ingen kodeliste med id '{id}'." }) : Results.Ok(KodelisteDto.FraEntitet(k));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("SettKodelisteStatus")
    .WithSummary("Endrer status (§3.1 i domenemodellen) — avvises for ekstern-referanse.");

// ---------- Virksomhetskatalog og gruppemodell (docs/20) ----------
// RBAC (docs/20 §0 pkt. 3): skrivehandlinger attribueres til den innloggede brukerens EGEN
// virksomhet/navn (bruker.Navn som opprettetAv/behandletAv) — ingen per-virksomhet skriveperre på
// disse delte, nasjonale tabellene.

app.MapPost("/api/virksomhetsbegrep", async (HttpRequest request, VirksomhetsbegrepRequest body,
        VirksomhetsbegrepTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var opprettet = await register.OpprettVirksomhetsbegrepAsync(
                body.VirksomhetId, body.Term, bruker.Navn, body.SkosUrl, body.Navneformgrunn, ct);
            return Results.Created($"/api/begreper/{opprettet.Id}", BegrepDto.FraEntitet(opprettet));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("OpprettVirksomhetsbegrep")
    .WithSummary("Navneform brukt om en virksomhet i rettskildetekst (docs/20 §2.3) — f.eks. 'Mattilsynet'.");

app.MapGet("/api/virksomheter/{id:guid}/begrep", async (Guid id, bool? visAvviste, VirksomhetsbegrepTjeneste register,
        AktoridentitetTjeneste identitet, RegelIdeDbContext db, CancellationToken ct) =>
    {
        // [ENDRET, issue #385] ?visAvviste=true tar med avviste navneforslag (arkivert, med hvem og hvorfor).
        var begreper = (await register.AlleVirksomhetsbegrepForAsync(id, ct))
            .Concat(visAvviste == true ? await identitet.AvvisteNavneformerAsync(id, ct) : []).ToList();
        // [Ny, Johanns avgjørelse P4 på #397] Hjemmel i konsolidert DEL-tekst fra før 2001 → «ikke kontrollert mot kunngjort tekst».
        var ukontrollert = await KunngjortKontroll.UkontrollerteAsync(db, begreper.Where(b => b.LovkildeId is not null).Select(b => b.LovkildeId!.Value), ct);
        return Results.Ok(begreper.Select(b => BegrepDto.FraEntitet(b) with
        {
            IkkeKontrollertMotKunngjort = b.LovkildeId is { } k && ukontrollert.Contains(k),
        }));
    })
    .WithOpenApi()
    .WithName("HentVirksomhetsbegrepForVirksomhet")
    .WithSummary("Lister navneformer (inkl. synonymer) brukt om denne virksomheten i rettskildetekst.");

// [Ny, nemnd/sekretariat-runden, 2026-09-09] Sett grunnen på en EKSISTERENDE navneform — se
// VirksomhetsbegrepTjeneste.SettNavneformgrunnAsync for hvorfor dette manglet.
app.MapPost("/api/virksomhetsbegrep/{id:guid}/navneformgrunn", async (Guid id, HttpRequest request,
        SettNavneformgrunnRequest body, VirksomhetsbegrepTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            return await register.SettNavneformgrunnAsync(id, body.Navneformgrunn, bruker.Navn, ct)
                ? Results.Ok(new { oppdatert = true })
                : Results.NotFound(new { feil = $"Ingen navneform med id '{id}'." });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("SettNavneformgrunn")
    .WithSummary("Setter eller fjerner grunnen (gjeldende/utgatt/kortform/feilskriving/parallellnavn) på en navneform.");

// [Ny, nemnd/sekretariat-runden, 2026-09-09] Sletting av én navneform. Fantes ikke i det hele tatt før
// dette — en dublett-navneform kunne opprettes, men ikke fjernes. Sletter taggene som peker på den i
// samme operasjon, se VirksomhetsbegrepTjeneste.SlettVirksomhetsbegrepAsync.
app.MapDelete("/api/virksomhetsbegrep/{id:guid}", async (Guid id, HttpRequest request,
        VirksomhetsbegrepTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var antallTagger = await register.SlettVirksomhetsbegrepAsync(id, bruker.Navn, ct);
        return antallTagger is null
            ? Results.NotFound(new { feil = $"Ingen navneform med id '{id}'." })
            : Results.Ok(new { slettet = true, antallTaggerSlettet = antallTagger.Value });
    })
    .WithOpenApi()
    .WithName("SlettVirksomhetsbegrep")
    .WithSummary("Sletter en navneform og tekst-taggene som peker på den. Ekte sletting, ikke statusendring.");

app.MapPost("/api/gruppebegrep", async (HttpRequest request, GruppebegrepRequest body,
        VirksomhetsbegrepTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            // [ENDRET, issue #310] Nodetype påkrevd (klasse/rolle/omrade — organ fjernet i #311) — ingen nye 'gruppe'-begrep.
            if (string.IsNullOrWhiteSpace(body.Nodetype))
            {
                return Results.BadRequest(new { feil = "Nodetype er påkrevd: klasse, rolle eller omrade (issue #310/#311). Ingen gjettet fallback." });
            }
            // [ENDRET, issue #418] Hjemmelsstedet og utsagnsstatusen kan følge med (rollen «lokal barnehagemyndighet» som forslag).
            var utsagn = body.Kunnskapsstatus is null && body.Begrunnelse is null && body.Godkjenning is null && body.OppdagelsesKilde is null
                         && string.IsNullOrWhiteSpace(body.LovreferanseEid)
                ? null
                : new VirksomhetsbegrepTjeneste.Begrepsutsagn(body.Kunnskapsstatus, body.Begrunnelse, body.Godkjenning, body.OppdagelsesKilde);
            var opprettet = await register.OpprettGruppebegrepAsync(body.Nodetype, body.LovkildeId, body.Term, bruker.Navn,
                string.IsNullOrWhiteSpace(body.LovreferanseEid) ? null : body.LovreferanseEid.Trim(), ct, utsagn);
            return Results.Created($"/api/begreper/{opprettet.Id}", BegrepDto.FraEntitet(opprettet));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("OpprettGruppebegrep")
    .WithSummary("Gruppebegrep (docs/20 §2.4) — Term+LovkildeId er sammen begrepets identitet, f.eks. 'forurensningsmyndighet' i " +
        "forurensningsloven. [ENDRET, issue #298] LovkildeId=null oppretter et FAST, nasjonalt gruppebegrep (identitet = kun Term). " +
        "[ENDRET, issue #310] Nodetype (klasse|rolle|omrade) er påkrevd — det er begrepets TYPE; gruppefunksjonen har alle.");

// [Ny, issue #310 «nodetype-akse»] Setter nodetypen på et eksisterende begrep med gruppefunksjon — veien for
// å reklassifisere de 'gruppe'-radene som ikke sto på Johanns liste (andre miljøer) uten en ny migrasjon.
app.MapPut("/api/gruppebegrep/{id:guid}/nodetype", async (Guid id, HttpRequest request, SettNodetypeRequest body,
        VirksomhetsbegrepTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var oppdatert = await register.SettNodetypeAsync(id, body.Nodetype, bruker.Navn, ct);
            return oppdatert is null
                ? Results.NotFound(new { feil = $"Fant ikke noe gjeldende begrep med gruppefunksjon med id '{id}'." })
                : Results.Ok(BegrepDto.FraEntitet(oppdatert));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("SettNodetypePaGruppebegrep")
    .WithSummary("Issue #310 — setter nodetypen (klasse|rolle|omrade; organ fjernet i #311) på et begrep med gruppefunksjon. " +
        "Tildelinger, medlemskap og tagger følger uendret med (de peker på begrepets id).");

app.MapGet("/api/rettskilder/{lovkildeId:guid}/gruppebegrep", async (Guid lovkildeId, VirksomhetsbegrepTjeneste register, CancellationToken ct) =>
        Results.Ok((await register.AlleGruppebegrepForLovAsync(lovkildeId, ct)).Select(BegrepDto.FraEntitet)))
    .WithOpenApi()
    .WithName("HentGruppebegrepForLov")
    .WithSummary("Lister gruppebegrep definert for denne loven.");

app.MapGet("/api/gruppebegrep", async (VirksomhetsbegrepTjeneste register, CancellationToken ct) =>
        Results.Ok((await register.AlleGruppebegrepAsync(ct)).Select(BegrepDto.FraEntitet)))
    .WithOpenApi()
    .WithName("HentAlleGruppebegrep")
    .WithSummary("Lister ALLE gruppebegrep på tvers av lover — søk/velg-grunnlag for å opprette en myndighetstildeling (docs/13-backlog.md §8.1 punkt 1).");

// ---------- Strukturkanter (issue #311 «Strukturmodell 6», docs/33 §4.3) ----------
// [Ny, issue #311] ÉN endepunktfamilie for alle strukturutsagn — erstatter /api/myndighetstildelinger,
// /api/gruppemedlemskap og /api/virksomhet-relasjoner (skriveveiene er FJERNET, ikke fasader: «ingen
// parallell skrivevei», Johanns valg A). Lesefasadene som nettside-eksporten bruker
// (/api/virksomheter/{id}/myndighetstildelinger, /api/gruppebegrep/{id}/tildelinger|medlemsgrupper|
// overordnede-grupper) står igjen som tynne fasader — nettside/ er Johanns domene, og skriptet skal virke uendret.
var strukturkanter = app.MapGroup("/api/strukturkanter").WithOpenApi();

strukturkanter.MapGet("/", async (Guid? virksomhetId, Guid? begrepId, string? kategori, string? status, bool? gjeldende,
        string? familie, string? undertype, bool? visAvviste, Guid? hjemmelRettskildeId, StrukturkantTjeneste tjeneste, CancellationToken ct) =>
    {
        try
        {
            // [Ny, issue #355 AC4] ?undertype= avgrenser til én undertype («hvem kan sette inn en fast dommer?» = K oppnevning med
            // undertype utnevning, ikke konstitusjon). Lukket liste (Strukturkanter.Undertyper) — en ukjent verdi er en feil, ikke tomt svar.
            if (undertype is not null && !Strukturkanter.Undertyper.Values.Any(u => u.Contains(undertype)))
            {
                return Results.BadRequest(new { feil = $"Ukjent undertype '{undertype}'. Gyldige verdier: "
                    + string.Join(", ", Strukturkanter.Undertyper.Values.SelectMany(u => u).Distinct()) + "." });
            }
            if (virksomhetId is not null && begrepId is not null)
            {
                return Results.BadRequest(new { feil = "Oppgi virksomhetId ELLER begrepId, ikke begge." });
            }
            if (virksomhetId is null && begrepId is null && status == Strukturkanter.Avvist)
            {
                // [Ny, issue #313 / #374] «Vis avviste» i forslagskøen: de avviste, valgfritt for én hjemmel.
                return Results.Ok((await tjeneste.HentAvvisteAsync(hjemmelRettskildeId, ct))
                    .Where(v => kategori == null || v.Kategori == kategori).Select(StrukturkantDto.FraVisning));
            }
            if (virksomhetId is null && begrepId is null)
            {
                // [ENDRET, issue #367] status=forslag (alle ventende); foreslatt_av_ai/maskinelt_foreslatt godtas for bakoverkompatibilitet.
                if (status is not ("forslag" or "maskinelt_foreslatt" or "foreslatt_av_ai"))
                {
                    return Results.BadRequest(new { feil = "Oppgi virksomhetId eller begrepId (eller status=forslag for forslagskøen)." });
                }
                var forslag = await tjeneste.HentForslagAsync(ct);
                return Results.Ok(forslag.Where(v => (kategori == null || v.Kategori == kategori) && (familie == null || v.Familie == familie)
                        && (undertype == null || v.Undertype == undertype)
                        && (hjemmelRettskildeId == null || v.HjemmelRettskildeId == hjemmelRettskildeId))
                    .Select(StrukturkantDto.FraVisning));
            }
            var node = virksomhetId is { } v ? Kantnode.Virksomhet(v) : Kantnode.Begrep(begrepId!.Value);
            var kanter = await tjeneste.HentForNodeAsync(node, kategori, gjeldende ?? false, ct, familie, visAvviste ?? false);
            return Results.Ok(kanter
                .Where(k => (status == null || k.Status == status) && (undertype == null || k.Undertype == undertype))
                .OrderBy(k => Array.IndexOf(Strukturkanter.Kategorier, k.Kategori))
                .ThenBy(k => k.Visningstekst, StringComparer.Ordinal)
                .Select(StrukturkantDto.FraVisning));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("HentStrukturkanter")
    .WithSummary("Issue #311 — strukturkantene for én node (virksomhetId ELLER begrepId), i begge retninger, med " +
        "visningstekst fra nodens side. ?kategori=R|K|M|O|A|G|I|T avgrenser, ?gjeldende=true filtrerer på " +
        "gyldighet (kantens egne datoer + hjemmelens status, docs/29 §Del B). Uten node: ?status=forslag " +
        "gir forslagskøen ([ENDRET #367] alle ventende godkjenninger). [Ny, #341] ?familie=struktur|oppnevning|styring|normgivning|kontroll|klage_overproving|vedtak|sanksjon " +
        "gir bare kompetansekantene i den familien. [Ny, #355] ?undertype=utnevning|konstitusjon|avskjed|tilbakekall|anke|… gir bare " +
        "kantene med den undertypen («hvem kan sette inn en fast dommer?»: begrepId=dommer&kategori=K&undertype=utnevning).");

// [Ny, Johanns beslutning 2026-10-07] Arbeidslista over forvaltningsstruktur som mangler forankring i en
// rettskilde: kanter UTEN hjemmel i korpus, filtrert på kildetypen (standard nettside_annet — «bare
// dokumentert på en nettside»). ?kildetype=alle gir alle kanter uten korpus-hjemmel.
strukturkanter.MapGet("/uten-korpusforankring", async (string? kildetype, StrukturkantTjeneste tjeneste, CancellationToken ct) =>
    {
        try
        {
            var type = kildetype switch { null or "" => Strukturkanter.NettsideAnnet, "alle" => null, _ => kildetype };
            return Results.Ok((await tjeneste.HentUtenKorpusforankringAsync(type, ct)).Select(StrukturkantDto.FraVisning));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("HentStrukturkanterUtenKorpusforankring")
    .WithSummary("Kanter som BARE er dokumentert utenfor korpus, per kildetype (kgl_res|instruks|tildelingsbrev|vedtekter|" +
        "styrevedtak|forarbeider|nettside_annet; standard nettside_annet, «alle» = alle typer) — arbeidslista over struktur " +
        "som mangler forankring i en rettskilde.");

strukturkanter.MapGet("/{id:guid}", async (Guid id, StrukturkantTjeneste tjeneste, CancellationToken ct) =>
        await tjeneste.HentAsync(id, ct) is { } v
            ? Results.Ok(StrukturkantDto.FraVisning(v))
            : Results.NotFound(new { feil = $"Ingen strukturkant med id '{id}'." }))
    .WithName("HentStrukturkant")
    .WithSummary("Issue #311 — én strukturkant.");

strukturkanter.MapPost("/", async (HttpRequest request, StrukturkantRequest body, StrukturkantTjeneste tjeneste,
        RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        if (body.Polaritet is null)
        {
            // docs/33 §5.2 (#308): «polaritet må være satt (ingen standardverdi)» — samme regel for et menneske.
            return Results.BadRequest(new { feil = "Polaritet må oppgis (positiv|negativ). Ingen standardverdi gjettes." });
        }
        try
        {
            Kantnode? til = body.TilVirksomhetId is null && body.TilBegrepId is null
                ? null
                : new Kantnode(body.TilVirksomhetId, body.TilBegrepId);
            var resultat = await tjeneste.OpprettAsync(new NyStrukturkant(
                body.Kategori, body.Typekode, new Kantnode(body.FraVirksomhetId, body.FraBegrepId), til,
                body.HjemmelRettskildeId, body.HjemmelEid, body.KildeUtenforKorpusTekst, body.KildeUtenforKorpusLenke,
                body.Paragrafspenn?.Select(p => new ParagrafspennPar(p.FraEid, p.TilEid)).ToList(), body.AvgrensningTekst,
                body.Objekt, body.Polaritet, body.GyldigFra, body.GyldigTil, body.Kommentar,
                KildeUtenforKorpusType: body.KildeUtenforKorpusType,
                KildeUtenforKorpusDokumentasjon: body.KildeUtenforKorpusDokumentasjon,
                Normform: body.Normform, Grunnlag: body.Grunnlag,
                Delegeringsadgang: body.Delegeringsadgang, DelegeringSlutning: body.DelegeringSlutning, // [ENDRET, #367 / #335]
                Undertype: body.Undertype, Modalitet: body.Modalitet, // [Ny, #352] undertype, [Ny, #353] modalitet
                Status: body.Status ?? Strukturkanter.Godkjent, Kunnskapsstatus: body.Kunnskapsstatus, Begrunnelse: body.Begrunnelse,
                Tolkningsargumenter: body.Tolkningsargumenter, Premisser: body.Premisser), bruker.Navn, ct); // [Ny, #367]
            var dto = StrukturkantDto.FraVisning((await tjeneste.HentAsync(resultat.Kant.Id, ct))!);
            // 201 for en ny kant, 200 når et identisk utsagn alt fantes (idempotent — StrukturkantTjeneste.OpprettAsync).
            return resultat.VarNy ? Results.Created($"/api/strukturkanter/{dto.Id}", dto) : Results.Ok(dto);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OpprettStrukturkant")
    .AddEndpointFilter(async (ctx, next) =>
    {
        // [Ny, issue #367] Et menneske registrerer ikke et MASKINELT forslag — det kommer fra KI-/mønsterlaget.
        var body = ctx.Arguments.OfType<StrukturkantRequest>().FirstOrDefault();
        return body?.Status == Strukturkanter.MaskineltForeslatt
            ? Results.BadRequest(new { feil = "Status 'maskinelt_foreslatt' settes bare av KI-/mønsterlaget. Bruk manuelt_foreslatt, faglig_vurdert eller godkjent." })
            : await next(ctx);
    })
    .WithSummary("Issue #311 — registrerer ett strukturutsagn (R/K/M/O/A/G/I/T) med hjemmel ELLER kilde utenfor korpus, " +
        "avgrensning, polaritet og gyldighet. Et menneskes registrering lagres som 'validert'/'manuell'. Typekoden må " +
        "finnes for kategorien, nodene må ha lovlig type, og M/O kan ikke lukke en sykel (400 med kjeden navngitt).");

// [Ny, issue #330, 2026-10-08] Den første oppdateringsveien for en eksisterende kant — bare avgrensningen.
// Bestilt for Energiklagenemnda-raden (Johann 2026-10-08: «Gjøres via API-et», ikke i migrasjonen): kanten er
// riktig i retning, men mangler avgrensning til § 1 annet ledd. Type, ender og hjemmel er kantens IDENTITET og
// endres ikke her — feil der rettes ved å slette og registrere på nytt.
strukturkanter.MapPut("/{id:guid}/avgrensning", async (Guid id, HttpRequest request, OppdaterStrukturkantAvgrensningRequest body,
        StrukturkantTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var kant = await tjeneste.OppdaterAvgrensningAsync(
                id, body.Paragrafspenn?.Select(p => new ParagrafspennPar(p.FraEid, p.TilEid)).ToList(), body.AvgrensningTekst,
                bruker.Navn, ct);
            return kant is null
                ? Results.NotFound(new { feil = $"Ingen strukturkant med id '{id}'." })
                : Results.Ok(StrukturkantDto.FraVisning((await tjeneste.HentAsync(id, ct))!));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OppdaterStrukturkantAvgrensning")
    .WithSummary("Issue #330 — erstatter avgrensningen (paragrafspenn + tekst) på en eksisterende kant. Hver eId må finnes " +
        "i korpus; M/I med hjemmel krever spenn; en endring som ville gitt en dublett av en annen kant avvises (400). " +
        "Gammel og ny verdi logges i Proveniens.");

strukturkanter.MapPost("/{id:guid}/godkjenn", async (Guid id, HttpRequest request, StrukturkantTjeneste tjeneste,
        RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            return await tjeneste.GodkjennAsync(id, bruker.Navn, ct) is null
                ? Results.NotFound(new { feil = $"Ingen strukturkant med id '{id}'." })
                : Results.Ok(StrukturkantDto.FraVisning((await tjeneste.HentAsync(id, ct))!));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("GodkjennStrukturkant")
    .WithSummary("Issue #311 (#285 AC6) — et menneske bekrefter et forslag ([ENDRET #367] maskinelt_foreslatt/manuelt_foreslatt/faglig_vurdert → godkjent).");

strukturkanter.MapPost("/{id:guid}/avvis", async (Guid id, HttpRequest request, StrukturkantTjeneste tjeneste,
        RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            // [ENDRET, issue #313 / #374] Kroppen er valgfri ({ begrunnelse }) — eldre klienter sender ingen.
            var body = await LesValgfriAvvisningAsync(request, ct);
            return await tjeneste.AvvisAsync(id, bruker.Navn, body?.Begrunnelse, ct) is null
                ? Results.NotFound(new { feil = $"Ingen ventende strukturkant med id '{id}'." })
                : Results.Ok(StrukturkantDto.FraVisning((await tjeneste.HentAsync(id, ct))!));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("AvvisStrukturkant")
    .WithSummary("Issue #311 — avviser et forslag. [ENDRET #313/#374] Setter status avvist med hvem, når og valgfri begrunnelse " +
        "({ begrunnelse }); raden slettes ikke og vises bare med «vis avviste». Bare forslag; en godkjent kant slettes med DELETE.");

// [Ny, issue #313 AC4] Forhåndsvisning: slik kanten blir seende ut på aktørsidene og rettskildesiden.
strukturkanter.MapGet("/{id:guid}/forhandsvisning", async (Guid id, StrukturkantTjeneste tjeneste, CancellationToken ct) =>
        await tjeneste.ForhandsvisAsync(id, ct) is { } f
            ? Results.Ok(StrukturkantForhandsvisningDto.Fra(f))
            : Results.NotFound(new { feil = $"Ingen strukturkant med id '{id}'." }))
    .WithName("ForhandsvisStrukturkant")
    .WithSummary("Issue #313 — visningsteksten fra fra-nodens side, til-nodens side og rettskildesiden (samme beregning som sidene).");

// [Ny, issue #367 AC3, docs/34 §4] Revisjon: en ny rad som erstatter den gamle; den gamle blir foreldet (slettes ikke).
strukturkanter.MapPost("/{id:guid}/revisjon", async (Guid id, HttpRequest request, StrukturkantRequest body, StrukturkantTjeneste tjeneste,
        RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        if (body.Polaritet is null) return Results.BadRequest(new { feil = "Polaritet må oppgis (positiv|negativ). Ingen standardverdi gjettes." });
        if (body.Status == Strukturkanter.MaskineltForeslatt)
        {
            return Results.BadRequest(new { feil = "Status 'maskinelt_foreslatt' settes bare av KI-/mønsterlaget." });
        }
        try
        {
            Kantnode? til = body.TilVirksomhetId is null && body.TilBegrepId is null ? null : new Kantnode(body.TilVirksomhetId, body.TilBegrepId);
            var ny = await tjeneste.ReviderAsync(id, new NyStrukturkant(
                body.Kategori, body.Typekode, new Kantnode(body.FraVirksomhetId, body.FraBegrepId), til,
                body.HjemmelRettskildeId, body.HjemmelEid, body.KildeUtenforKorpusTekst, body.KildeUtenforKorpusLenke,
                body.Paragrafspenn?.Select(p => new ParagrafspennPar(p.FraEid, p.TilEid)).ToList(), body.AvgrensningTekst,
                body.Objekt, body.Polaritet, body.GyldigFra, body.GyldigTil, body.Kommentar,
                KildeUtenforKorpusType: body.KildeUtenforKorpusType, KildeUtenforKorpusDokumentasjon: body.KildeUtenforKorpusDokumentasjon,
                Normform: body.Normform, Grunnlag: body.Grunnlag, Delegeringsadgang: body.Delegeringsadgang,
                DelegeringSlutning: body.DelegeringSlutning, Undertype: body.Undertype, Modalitet: body.Modalitet,
                Status: body.Status ?? Strukturkanter.Godkjent, Kunnskapsstatus: body.Kunnskapsstatus, Begrunnelse: body.Begrunnelse,
                Tolkningsargumenter: body.Tolkningsargumenter, Premisser: body.Premisser), bruker.Navn, ct);
            return ny is null
                ? Results.NotFound(new { feil = $"Ingen gjeldende strukturkant med id '{id}'." })
                : Results.Created($"/api/strukturkanter/{ny.Id}", StrukturkantDto.FraVisning((await tjeneste.HentAsync(ny.Id, ct))!));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("ReviderStrukturkant")
    .WithSummary("Issue #367 — reviderer en kant: ny rad med erstatterKantId = den gamle, den gamle blir foreldet (ikke slettet). " +
        "Samme felt og validering som POST /api/strukturkanter, inkludert kunnskapsstatus med grunnlag.");

// [Ny, issue #312, Johanns beslutning 2026-10-08] Samlet godkjenning av forslag per hjemmel (domstolkantene fra
// inndelingsforskriften). Hver kant logges i Proveniens av GodkjennAsync.
strukturkanter.MapGet("/forslag-per-hjemmel", async (StrukturkantTjeneste tjeneste, CancellationToken ct) =>
        Results.Ok((await tjeneste.ForslagPerHjemmelAsync(ct))
            .Select(g => new { hjemmelRettskildeId = g.RettskildeId, tittel = g.Tittel, antall = g.Antall })))
    .WithName("HentStrukturkantForslagPerHjemmel")
    .WithSummary("Issue #312 — ventende forslag gruppert på hjemmelsrettskilde (grunnlaget for samlet godkjenning).");

strukturkanter.MapPost("/godkjenn-alle", async (Guid hjemmelRettskildeId, string? oppdagelseskildePrefiks, HttpRequest request,
        StrukturkantTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var antall = await tjeneste.GodkjennAlleForHjemmelAsync(hjemmelRettskildeId, oppdagelseskildePrefiks, bruker.Navn, ct);
        return Results.Ok(new { godkjent = antall });
    })
    .WithName("GodkjennAlleStrukturkantForslagForHjemmel")
    .WithSummary("Issue #312 — godkjenner alle ventende forslag hjemlet i én rettskilde (valgfritt avgrenset til en " +
        "oppdagelseskilde-prefiks, f.eks. 'monster:'). Hver kant får sin egen proveniensrad.");

strukturkanter.MapPost("/avvis-alle", async (Guid hjemmelRettskildeId, string? oppdagelseskildePrefiks, HttpRequest request,
        StrukturkantTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var body = await LesValgfriAvvisningAsync(request, ct);
        var antall = await tjeneste.AvvisAlleForHjemmelAsync(hjemmelRettskildeId, oppdagelseskildePrefiks, bruker.Navn, body?.Begrunnelse, ct);
        return Results.Ok(new { avvist = antall });
    })
    .WithName("AvvisAlleStrukturkantForslagForHjemmel")
    .WithSummary("Issue #313 — avviser alle ventende maskinelle forslag hjemlet i én rettskilde (valgfritt én oppdagelseskilde-prefiks), " +
        "med valgfri felles begrunnelse. Radene slettes ikke (#374).");

strukturkanter.MapDelete("/{id:guid}", async (Guid id, HttpRequest request, StrukturkantTjeneste tjeneste,
        RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        return await tjeneste.SlettAsync(id, bruker.Navn, ct)
            ? Results.NoContent()
            : Results.NotFound(new { feil = $"Ingen strukturkant med id '{id}'." });
    })
    .WithName("SlettStrukturkant")
    .WithSummary("Issue #311 — sletter en strukturkant uansett status (logges i Proveniens).");

// ---- [Ny, issue #312 «Strukturmodell 7: områderegister», 2026-10-08] Områdeoppslag (AC5, docs/32 S6/S8) ----
var omrader = app.MapGroup("/api/omrader").WithOpenApi();

omrader.MapGet("/kommuner/{kommunenummer}/tilhorighet", async (string kommunenummer, OmradeOppslagTjeneste tjeneste, CancellationToken ct) =>
    {
        var svar = await tjeneste.ForKommunenummerAsync(kommunenummer, ct);
        return svar is null
            ? Results.NotFound(new { feil = $"Ingen gjeldende kommune med nummer '{kommunenummer}' i områderegisteret." })
            : Results.Ok(KommuneTilhorighetDto.Fra(svar));
    })
    .WithName("HentKommuneTilhorighet")
    .WithSummary("Issue #312 AC5 — gitt et kommunenummer: fylke, tingrett, lagsogn, lagdømme, lagmannsrett, statsforvalter, " +
        "helseregion og RHF, beregnet fra strukturkantene. Hver rubrikk har status entydig | ikke_entydig | mangler — ved flere " +
        "kandidater velges ingen.");

omrader.MapGet("/{id:guid}/tilhorighet", async (Guid id, OmradeOppslagTjeneste tjeneste, CancellationToken ct) =>
    {
        var svar = await tjeneste.ForKommuneAsync(id, ct);
        return svar is null
            ? Results.NotFound(new { feil = $"'{id}' er ikke et gjeldende kommuneområde." })
            : Results.Ok(KommuneTilhorighetDto.Fra(svar));
    })
    .WithName("HentOmradeTilhorighet")
    .WithSummary("Issue #312 — samme oppslag som /kommuner/{kommunenummer}/tilhorighet, på områdets begrep-id (BegrepDetalj).");

// [Ny, issue #353 AC5, docs/32 S6] «Hvem har kommune X samarbeidsplikt med?» — pliktene (P) som gjelder kommunen, med motparten
// løst via område der strukturen avgjør det, og et synlig hull der den ikke gjør det (helseregionene: ekstern kilde, #340).
omrader.MapGet("/kommuner/{kommunenummer}/plikter", async (string kommunenummer, string? type, OmradeOppslagTjeneste tjeneste, CancellationToken ct) =>
    {
        try
        {
            var svar = await tjeneste.PlikterForKommunenummerAsync(kommunenummer, string.IsNullOrWhiteSpace(type) ? null : type, ct);
            return svar is null
                ? Results.NotFound(new { feil = $"Ingen gjeldende kommune med nummer '{kommunenummer}' i områderegisteret." })
                : Results.Ok(KommunePlikterDto.Fra(svar));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("HentKommunePlikter")
    .WithSummary("Issue #353 AC5 — gitt et kommunenummer (og valgfritt ?type=samarbeid|avtale|betaling|bistand|informasjon|" +
        "konsultasjon): pliktene som gjelder kommunen (direkte, via registrert medlemskap, eller fra en klasse uten registrert " +
        "medlemskap — med hull), og motparten per plikt: konkret | entydig | ikke_entydig | mangler | ikke_angitt.");

// [Ny, issue #390 AK 1, docs/33 §5.13] «Område og tilhørighet» sett fra aktøren: det som avledes via territoriet (fylke, tingrett og
// rettssted, lagsogn, lagdømme, lagmannsrett, statsforvalter, helseregion, RHF, valgkrets, klasser), hvert svar med premissene og det
// svakeste premisset. Ingenting lagres (#345).
// [Ny, barnehagedemoen PR 2, docs/17 §12] Kjeden for en lov: mastertjenestene med hjemmel i loven eller forskriftene etter den, premissene
// (ansvarlig, klageinstans, deltaker) og, med ?virksomhet=, svaret for den virksomheten. Bare lesing.
app.MapGet("/api/kjeden", async (KjedeTjeneste kjede, CancellationToken ct) =>
        Results.Ok((await kjede.OversiktAsync(ct)).Select(x => new { rettskildeId = x.RettskildeId, tittel = x.Tittel, antallTjenester = x.AntallTjenester })))
    .WithName("HentKjedeoversikt")
    .WithSummary("Barnehagedemoen PR 4 — lovene som har en kjede (mastertjenester med hjemmel i loven eller forskriftene etter den), med antall tjenester.");

// [ENDRET, KI-sporet PR 1, prosjekteierens avgjørelser 2026-12-07] ?spor=ki|kvalitetssikret, standard ki. Samme rader, to filtre (Spor).
app.MapGet("/api/kjeden/{rettskildeId:guid}", async (Guid rettskildeId, Guid? virksomhet, string? spor, KjedeTjeneste kjede, CancellationToken ct) =>
    {
        var sporet = Spor.Tolk(spor);
        if (sporet is null) return Results.BadRequest(new { feil = $"Ukjent spor '{spor}'. Gyldige: {string.Join(", ", Spor.Alle)}." });
        var svar = await kjede.ForRettskildeAsync(rettskildeId, virksomhet, sporet, ct);
        return svar is null
            ? Results.NotFound(new { feil = $"Ingen rettskilde med id '{rettskildeId}', eller ingen virksomhet med id '{virksomhet}'." })
            : Results.Ok(KjedeDto.Fra(svar));
    })
    .WithName("HentKjeden")
    .WithSummary("Barnehagedemoen PR 2 — kjeden rettskilde → virksomhet → tjeneste: mastertjenester med hjemler, premisser og status etter " +
        "svakeste premiss; med ?virksomhet= også om virksomheten yter dem og hvem som er klageinstans for den. Hull vises, gjettes ikke. " +
        "KI-sporet PR 1: ?spor=ki (standard, også maskinelle forslag) eller ?spor=kvalitetssikret (bare godkjent eller faglig vurdert); " +
        "merker per ledd med regelen og den målte presisjonen fra data/fasit/presisjon.json.");

// [Ny, KI-sporet PR 1] Presisjonsregisteret slik API-et har det innebygd: regel → måling (eller null = ikke målt). Bare lesing.
app.MapGet("/api/presisjon", () =>
    {
        var fil = Presisjonsregister.Standard.Fil;
        return Results.Ok(new { versjon = fil.Versjon, metode = fil.Metode, regler = fil.Regler.Select(PresisjonRegelDto.Fra).ToList() });
    })
    .WithName("HentPresisjonsregister")
    .WithSummary("KI-sporet PR 1 — målt presisjon per maskinell regel (Wilson 95 %), eller null når regelen ikke er målt. Kilde: data/fasit/presisjon.json.");

// [Ny, Johanns svar 2026-12-07 (2)] Rollen «kommunens klageorgan» som maskinelt forslag, bare synlig i KI-sporet. Tørrkjøring er standard;
// ?skriv=true skriver. Idempotent. Etterpå kjøres tjenesteimporten og organimporten på nytt (NesteSteg i svaret).
app.MapPost("/api/ki-sporet/kommunens-klageorgan", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var r = await new KiSporRolleTjeneste(db).KommunensKlageorganAsync(skriv == true, bruker.Navn, ct);
        return r.Hull is null ? Results.Ok(r) : Results.UnprocessableEntity(r);
    })
    .WithName("KiSporetKommunensKlageorgan")
    .WithSummary("KI-sporet — rollen «kommunens klageorgan» som maskinelt forslag (forhåndsklassifiseringens hjemmel, fvl. § 28 andre ledd, " +
        "fortolkning), synlig bare i KI-sporet. Tørrkjøring er standard, ?skriv=true skriver; idempotent. 422 med hullet når hjemmelen mangler.");

// [Ny, KI-aktørsveipet, prosjekteierens avgjørelse 2026-12-07] Sveipet over alle gjeldende, delte rettskilder: kandidatnavn på organer klassifisert
// som a (kjent), b (ny, entydig i Enhetsregisteret), c (utgått navn i Enhetsregisteret), d (ikke aktør) eller e (tvetydig). Alt skrives som
// maskinelt forslag og vises bare i KI-sporet. Tørrkjøring er standard; ?skriv=true skriver. Idempotent. Gjør oppslag i Enhetsregisteret
// (bare organisasjonsnavn), med cache og pause, så kallet tar minutter.
app.MapPost("/api/ki-sporet/aktorsveip", async (bool? skriv, int? minForekomster, HttpRequest request, RegelIdeDbContext db,
        KiAktorsveipTjeneste tjeneste, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        if (minForekomster is < 1) return Results.BadRequest(new { feil = "minForekomster må være minst 1." });
        return Results.Ok(await tjeneste.KjorAsync(skriv == true, bruker.Navn, ct, minForekomster ?? 1));
    })
    .WithName("KiSporetAktorsveip")
    .WithSummary("KI-aktørsveipet — klassifiserer kandidatnavn på organer i hele korpuset (a–e) og skriver nye aktører, navneformer og utgåtte navn " +
        "som maskinelle forslag (docs/33 §5.23). Tørrkjøring er standard, ?skriv=true skriver; idempotent.");

// [Ny, prosjekteierens avgjørelse 2026-12-07] Rettinger som verifiseringen mot Forvaltningsdatabasen (Sikt) pekte på, med hjemmel i vedtakene i
// korpuset: Regelrådet og Dagligvaretilsynet blir nedlagte aktører med R avvikler (tekstfunn), Konkurransetilsynet blir etterfølger som fortolkning,
// og to etterfølgerkanter der forgjengeren lever, avvises. Databasen leses ikke og er ikke hjemmel (CLAUDE.md §24). Idempotent.
app.MapPost("/api/ki-sporet/fdb-rettinger", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, ForvaltningsdatabaseRettinger tjeneste,
        CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        return Results.Ok(await tjeneste.KjorAsync(skriv == true, bruker.Navn, ct));
    })
    .WithName("KiSporetFdbRettinger")
    .WithSummary("Rettingene etter verifiseringen mot Forvaltningsdatabasen (docs/33 §5.23.2): nedlagte aktører med R avvikler som tekstfunn, en " +
        "etterfølger som fortolkning, og avvisning av to etterfølgerkanter der forgjengeren lever. Tørrkjøring er standard, ?skriv=true skriver; idempotent.");

// [Ny, prosjekteierens avgjørelse 2026-12-08, docs/37 oppfølger 1] Lovlisten i Forvaltningsdatabasen som prioritering for KI-sveipene: gjeldende lover
// i korpuset der en koblet statlig aktør står i lovlisten og navnet står i loven, men DigRett ikke har noen kobling. Lager ingenting; bare lesing og
// åpne oppslag hos Sikt med cache i prosessen (første kall tar minutter). Svaret har Sikts sitering.
app.MapGet("/api/ki-sporet/prioritering", async (int? topp, KiPrioriteringTjeneste tjeneste, CancellationToken ct) =>
    {
        if (topp is < 1) return Results.BadRequest(new { feil = "topp må være minst 1." });
        try
        {
            return Results.Ok(await tjeneste.BeregnAsync(topp, ct));
        }
        catch (FdbUtilgjengeligException ex)
        {
            return Results.Json(new { feil = ex.Message }, statusCode: StatusCodes.Status502BadGateway);
        }
    })
    .WithName("KiSporetPrioritering")
    .WithSummary("Prioritering for KI-sveipene (docs/37 vedlegg): gjeldende lover i korpuset rangert etter antall statlige aktører som står i lovlisten i " +
        "Forvaltningsdatabasen (Sikt) og nevnes i loven, men ikke er koblet til loven hos oss, så etter forekomster. Lager ingen forslag eller kanter. " +
        "Med Sikts sitering. Første kall gjør oppslag hos Sikt og tar minutter; deretter cache i prosessen.");

// [Ny, prosjekteierens avgjørelse 2026-12-08, docs/37 oppfølger 2] M medlem_av fra de ti statsforvalterembetene til klassen «statsforvalter», med
// forvaltningsnivået som grunnlag og klassens hjemmel, som maskinelt forslag. Klassen har ingen medlemsregel. Tørrkjøring er standard; idempotent.
app.MapPost("/api/ki-sporet/statsforvalter-klasse", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, StatsforvalterKlasseTjeneste tjeneste,
        CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        return Results.Ok(await tjeneste.KjorAsync(skriv == true, bruker.Navn, ct));
    })
    .WithName("KiSporetStatsforvalterKlasse")
    .WithSummary("M medlem_av fra hvert embete med forvaltningsnivået statsforvalter til klassen koden peker på, som maskinelt forslag (fortolkning, " +
        "klassens hjemmel). Tørrkjøring er standard, ?skriv=true skriver; idempotent (docs/33 §5.23.3).");

// [Ny, prosjekteierens avgjørelse 2026-12-08, docs/37 oppfølger 3] R8 for oppgitte kilder: er kilden opphevet i sin helhet av en annen gjeldende
// primærkilde i korpus? Med bevis går den til kildefeilkøen (opphevet_av_annen_kilde). Uten bevis skrives ingenting. Tørrkjøring er standard.
app.MapPost("/api/kildefeil/opphevet-av-annen-kilde", async ([Microsoft.AspNetCore.Mvc.FromQuery] string[]? dokumentId, bool? skriv, HttpRequest request, RegelIdeDbContext db,
        OpphevetKildeTjeneste tjeneste, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        if (dokumentId is null || dokumentId.Length == 0) return Results.BadRequest(new { feil = "Oppgi minst én dokumentId (for eksempel LTI/forskrift/2003-03-21-348)." });
        return Results.Ok(await tjeneste.KjorAsync(dokumentId, skriv == true, bruker.Navn, ct));
    })
    .WithName("KildefeilOpphevetAvAnnenKilde")
    .WithSummary("R8 for oppgitte kilder (docs/33 §5.15): kilden står som gjeldende, men en annen gjeldende primærkilde opphever den i sin helhet " +
        "(«Endrer» og teksten, også formelen i noden over). Med bevis til kildefeilkøen; uten bevis skrives ingenting. ?dokumentId= kan gjentas. " +
        "Tørrkjøring er standard, ?skriv=true skriver; idempotent.");

// [Ny, prosjekteierens avgjørelse 2026-12-08] KI-sveipene på de fem lovene Forvaltningsdatabasens lovliste peker ut som viktigst (docs/37 §10):
// strukturforslag fra mønsterlaget og KI-laget for loven og forskriftene, med aktørklassifiseringen og taggingen lasteren gjør, og deretter
// hjemmelsstatus og funnreglene avgrenset til de samme kildene. Alt er maskinelle forslag. Tørrkjøring er standard (én transaksjon som rulles
// tilbake); ?skriv=true skriver. KI-laget leser de lagrede utdataene fra kaldkjøringen, så det som skrives, er det som er målt; ?kiKall=true kaller
// KI for kilder uten lagret fil og lagrer svaret. ?lov= (ELI eller kortnavnet i utvalget) kan gjentas; uten kjøres alle fem.
app.MapPost("/api/ki-sporet/prioriterte-lover", async (bool? skriv, bool? kiKall, bool? lovtidend, bool? flereHjemmelslover,
        [Microsoft.AspNetCore.Mvc.FromQuery] string[]? lov, HttpRequest request,
        RegelIdeDbContext db, KiSveipPrioriterteTjeneste tjeneste, IServiceProvider tjenester, IConfiguration konfig, IWebHostEnvironment miljo,
        CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var lover = lov is { Length: > 0 }
            ? lov.Select(l => KiSveipPrioriterteTjeneste.Utvalg.FirstOrDefault(u => u.Kortnavn == l)?.Eli ?? l).Distinct().ToList()
            : KiSveipPrioriterteTjeneste.Utvalg.Select(u => u.Eli).ToList();
        var mappe = konfig["RegelIde:KiSveipPrioriterte:Utdatamappe"]
            ?? Path.GetFullPath(Path.Combine(miljo.ContentRootPath, "..", "..", "data", "fasit", "strukturmodell", "ki-sveip-prioriterte", "ki-utdata"));
        var ki = kiKall == true ? tjenester.GetRequiredService<RegelIde.Data.Strukturkonvertering.KiStrukturkonverterer>() : null;
        var nullGirFunn = konfig.GetValue(HjemmelOpphevetFunnregel.KonfignokkelIkkeKlassifisertGirFunn,
            HjemmelOpphevetFunnregel.StandardIkkeKlassifisertGirFunn);
        return Results.Ok(await tjeneste.KjorAsync(lover, skriv == true, mappe, bruker.Navn, ki, lovtidend ?? true, nullGirFunn, ct,
            flereHjemmelslover == true));
    })
    .WithName("KiSporetPrioriterteLover")
    .WithSummary("KI-sveipene på de prioriterte lovene (prosjekteierens avgjørelse 2026-12-08): strukturforslag (mønster og lagret KI), aktørklassifisering " +
        "og tagger, hjemmelsstatus og funnreglene for loven og forskriftene. Bare maskinelle forslag. Tørrkjøring er standard, ?skriv=true skriver; " +
        "idempotent. ?kiKall=true kaller KI for kilder uten lagrede utdata. ?lovtidend=false hopper over Lovtidend-arkivet i hjemmelsstatusen. " +
        "?flereHjemmelslover=true tar med forskrifter som også har hjemmel i andre lover (standard: bare loven som eneste hjemmelslov, docs/37 §6).");

// [Ny, oppdraget 2026-12-16] KI-sveipet for aktører uten hjemmel (docs/37 §12): aktører uten egen hjemmelskant som ikke er dekket gjennom en klasse,
// koblet til lovene og forskriftene der de er nevnt med navn. Mønsterlaget først, KI-laget på resten, bare i leddene med navnet. Alt er maskinelle
// forslag. Tørrkjøring er standard (én transaksjon som rulles tilbake); ?skriv=true skriver. KI-laget leser lagrede utdata; ?kiKall=true kaller KI
// for kilder uten fil og lagrer svaret (?kiMaks=N begrenser, ?kiParallelle=N styrer samtidige kall). ?medKanter=true tar med de nye kantene.
app.MapPost("/api/ki-sporet/aktorer-uten-hjemmel", async (bool? skriv, bool? kiKall, int? kiMaks, int? kiParallelle, bool? medKanter, HttpRequest request,
        RegelIdeDbContext db, KiSveipPrioriterteTjeneste tjeneste, IServiceProvider tjenester, IConfiguration konfig, IWebHostEnvironment miljo,
        CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        if (kiMaks is < 0 || kiParallelle is < 1 or > 16) return Results.BadRequest(new { feil = "kiMaks må være minst 0, og kiParallelle mellom 1 og 16." });
        var mappe = konfig["RegelIde:KiSveipAktorer:Utdatamappe"]
            ?? Path.GetFullPath(Path.Combine(miljo.ContentRootPath, "..", "..", "data", "fasit", "strukturmodell", "ki-sveip-aktorer", "ki-utdata"));
        var ki = kiKall == true ? tjenester.GetRequiredService<RegelIde.Data.Strukturkonvertering.KiStrukturkonverterer>() : null;
        return Results.Ok(await tjeneste.KjorAktorerAsync(skriv == true, mappe, bruker.Navn, ki, medKanter == true, kiParallelle ?? 4, kiMaks, ct,
            pris: KiPris.FraKonfig(konfig)));
    })
    .WithName("KiSporetAktorerUtenHjemmel")
    .WithSummary("KI-sveipet for aktører uten hjemmel (docs/37 §12): målgruppen (med regel og grunn for hver aktør), mønsterlaget og så KI-laget i " +
        "leddene der aktøren er nevnt med navn, avgrenset til utsagnene med aktøren, og resultatet per aktør. Bare maskinelle forslag. Tørrkjøring er " +
        "standard, ?skriv=true skriver; idempotent. ?kiKall=true kaller KI for kilder uten lagrede utdata, med anslaget i svaret.");

// [Ny, oppdraget 2026-12-17 «komplett aktørliste»] Samme sveip for kommunene og fylkeskommunene som er nevnt med egennavn (docs/37 §13). #568 utelot
// dem (X3), fordi klassen dekker «kommunen». «Oslo kommune» er noe annet: et egennavn som bare treffer én kommune. Samme parametre og samme kode som
// over; bare målgruppen, formene, utdatamappen og tillegget til oppdagelseskilden (:kommuner-med-navn) er andre.
app.MapPost("/api/ki-sporet/kommuner-med-navn", async (bool? skriv, bool? kiKall, int? kiMaks, int? kiParallelle, bool? medKanter, HttpRequest request,
        RegelIdeDbContext db, KiSveipPrioriterteTjeneste tjeneste, IServiceProvider tjenester, IConfiguration konfig, IWebHostEnvironment miljo,
        CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        if (kiMaks is < 0 || kiParallelle is < 1 or > 16) return Results.BadRequest(new { feil = "kiMaks må være minst 0, og kiParallelle mellom 1 og 16." });
        var mappe = konfig["RegelIde:KiSveipKommuner:Utdatamappe"]
            ?? Path.GetFullPath(Path.Combine(miljo.ContentRootPath, "..", "..", "data", "fasit", "strukturmodell", "ki-sveip-kommuner", "ki-utdata"));
        var ki = kiKall == true ? tjenester.GetRequiredService<RegelIde.Data.Strukturkonvertering.KiStrukturkonverterer>() : null;
        return Results.Ok(await tjeneste.KjorAktorerAsync(skriv == true, mappe, bruker.Navn, ki, medKanter == true, kiParallelle ?? 4, kiMaks, ct,
            AktorSveipMalgrupper.Kommuner, KiPris.FraKonfig(konfig)));
    })
    .WithName("KiSporetKommunerMedNavn")
    .WithSummary("KI-sveipet for kommuner og fylkeskommuner som er nevnt med egennavn (docs/37 §13): målgruppen er de 371 kommunale aktørene, søkt " +
        "bare med egennavnet («Oslo kommune», ikke «kommunen» eller «Oslo»). Ellers som /api/ki-sporet/aktorer-uten-hjemmel: mønsterlaget, så KI-laget " +
        "på resten, bare maskinelle forslag, tørrkjøring som standard og ?skriv=true for å skrive.");

// [Ny, oppdraget 2026-12-23 «skjema til aktør og hjemmel», docs/40] Ansvarlig aktør og hjemmel for de høstede skjemaene, én kilde om gangen
// (Skjemakoblinger.Rekkefolge). Regellaget og KI-svarene ligger i data/fasit/skjema/; uten ?kiKall=true leses bare de lagrede svarene, så en kjøring
// mot den delte basen ikke kaller KI. Tørrkjøring er standard; ?skriv=true skriver skjemakoblinger, idempotent (samme mål gir samme rad, et mål
// som ikke lenger foreslås blir foreldet).
app.MapPost("/api/skjema/aktor-hjemmel", async (string kilde, bool? skriv, bool? kiKall, int? kiMaks, int? kiParallelle, bool? utenResultater,
        HttpRequest request, RegelIdeDbContext db, SkjemaAktorHjemmelTjeneste tjeneste, IServiceProvider tjenester, IConfiguration konfig,
        IWebHostEnvironment miljo, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        if (kiMaks is < 0 || kiParallelle is < 1 or > 16) return Results.BadRequest(new { feil = "kiMaks må være minst 0, og kiParallelle mellom 1 og 16." });
        var mappe = konfig["RegelIde:Skjemakobling:Mappe"]
            ?? Path.GetFullPath(Path.Combine(miljo.ContentRootPath, "..", "..", "data", "fasit", "skjema"));
        var regler = SkjemakoblingKonfig.Les(Path.Combine(mappe, "skjemakobling.json"));
        if (!regler.Kilder.ContainsKey(kilde))
            return Results.BadRequest(new { feil = $"Ukjent kilde «{kilde}». Kjente: {string.Join(", ", regler.Kilder.Keys)}." });
        var ki = kiKall == true ? tjenester.GetRequiredService<IKiAgentKlient>() : null;
        var modell = konfig["RegelIde:KiAgent:Modell"] ?? "ukjent-modell";
        var rapport = await tjeneste.KjorAsync(kilde, regler, Path.Combine(mappe, "ki-utdata"), skriv == true, bruker.Navn, ki, modell,
            kiParallelle ?? 4, kiMaks, ct, KiPris.FraKonfig(konfig));
        return Results.Ok(utenResultater == true ? rapport with { Resultater = [] } : rapport);
    })
    .WithName("SkjemaAktorHjemmel")
    .WithSummary("Skjemakoblingen (docs/40): ansvarlig aktør og hjemmel for hvert høstet skjema i én kilde (?kilde=statsforvalter_tjeneste osv.). Kilden, " +
        "regellaget, KI steg A og KI steg B (kontroll mot lovteksten), terskelen for sikker og usikker, og anslaget for KI. Bare maskinelle forslag. " +
        "Tørrkjøring er standard, ?skriv=true skriver; idempotent. ?kiKall=true kaller KI for skjema uten lagret svar.");

// [Ny, kilde 5 i skjemakoblingen, docs/40 §8] Flytter kommuneskjema som ligger under feil kommune (de 76 fra skjema.heroy.kommune.no, u18), etter
// forarbeidet (mangler-aktor.json). Kjøres før skjemakoblingen for kommune_tjeneste. Tørrkjøring er standard; ?skriv=true skriver. Idempotent.
app.MapPost("/api/skjema/kommune-tjeneste/domeneretting", async (bool? skriv, HttpRequest request, RegelIdeDbContext db,
        KommuneskjemaDomeneretting tjeneste, IConfiguration konfig, IWebHostEnvironment miljo, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var mappe = konfig["RegelIde:Skjemakobling:Mappe"]
            ?? Path.GetFullPath(Path.Combine(miljo.ContentRootPath, "..", "..", "data", "fasit", "skjema"));
        var fil = Path.Combine(mappe, "forarbeid", KommuneTjenesteHenter.Kildetype, "mangler-aktor.json");
        if (!File.Exists(fil)) return Results.BadRequest(new { feil = $"Fant ikke forarbeidet ({fil})." });
        return Results.Ok(await tjeneste.KjorAsync(KommuneskjemaDomeneretting.LesFasit(fil), skriv == true, ct));
    })
    .WithName("KommuneskjemaDomeneretting")
    .WithSummary("Flytter kommuneskjema som ligger under feil kommune (domenet tilhører en annen kommune, forarbeidet for kommune_tjeneste) til riktig " +
        "kommunes plassholdertjeneste, og til kildeposten med riktig organisasjonsnummer. Tørrkjøring er standard, ?skriv=true skriver; idempotent.");

// [Ny, kommunale mastertjenester 2026-12-24, docs/41 §5] Lovpålagte kommunale mastere og tilleggstyper fra data/fasit/tjenester/kommune-mastere.json,
// instanser per kommune der kommunen har skjema, og lokale avvik. Rekkefølgen: mastere → instanser → avvik. Alle er tørrkjøring som standard
// (?skriv=true skriver), idempotente og skriver proveniens. Bare regler, ingen KI.
string KommunemasterMappe(IConfiguration konfig, IWebHostEnvironment miljo) => konfig["RegelIde:Tjenestefasitmappe"]
    ?? Path.GetFullPath(Path.Combine(miljo.ContentRootPath, "..", "..", "data", "fasit", "tjenester"));

app.MapPost("/api/kommunetjenester/mastere", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, KommunemasterTjeneste tjeneste,
        IConfiguration konfig, IWebHostEnvironment miljo, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var fil = Path.Combine(KommunemasterMappe(konfig, miljo), KommunemasterTjeneste.Fasitfil);
        if (!File.Exists(fil)) return Results.BadRequest(new { feil = $"Fant ikke fasitfila ({fil})." });
        return Results.Ok(await tjeneste.MastereAsync(KommunemasterTjeneste.Les(fil), skriv == true, bruker.Navn, ct));
    })
    .WithName("KommunemastereImport")
    .WithSummary("Kommunale mastertjenester (docs/41): de lovpålagte masterne og tilleggstypene fra kommune-mastere.json, for gruppen «kommunene». " +
        "Gjenbrukte mastere (barnehageloven.json, sykt-barn.json) får bare de nye feltene. Tørrkjøring er standard, ?skriv=true skriver; idempotent.");

app.MapPost("/api/kommunetjenester/instanser", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, KommunemasterTjeneste tjeneste,
        IConfiguration konfig, IWebHostEnvironment miljo, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var fil = Path.Combine(KommunemasterMappe(konfig, miljo), KommunemasterTjeneste.Fasitfil);
        var skjemamappe = konfig["RegelIde:Skjemakobling:Mappe"]
            ?? Path.GetFullPath(Path.Combine(miljo.ContentRootPath, "..", "..", "data", "fasit", "skjema"));
        var eiere = Path.Combine(skjemamappe, "forarbeid", KommuneTjenesteHenter.Kildetype, "eiere.json");
        if (!File.Exists(fil) || !File.Exists(eiere)) return Results.BadRequest(new { feil = $"Fant ikke fasitfila ({fil}) eller forarbeidet ({eiere})." });
        var fasit = KommunemasterTjeneste.Les(fil);
        var (direkte, grunn) = KommunemasterTjeneste.Presisjonsporten(Presisjonsregister.Standard, fasit.Presisjon);
        return Results.Ok(await tjeneste.InstanserAsync(fasit, KommunemasterTjeneste.LesSkjema(eiere), direkte, grunn, skriv == true, bruker.Navn, ct));
    })
    .WithName("KommuneinstanserFraSkjema")
    .WithSummary("Kommunale mastertjenester (docs/41): instans per kommune × master der kommunen har skjema, og skjemaet (handlingen) koblet til " +
        "instansen. Over presisjonsterskelen (0,9, nedre grense 0,8) kobles skjemaet direkte; ellers blir det et forslag i handling_masterforslag. " +
        "Tørrkjøring er standard, ?skriv=true skriver; idempotent.");

app.MapPost("/api/kommunetjenester/avvik", async (string fil, bool? skriv, HttpRequest request, RegelIdeDbContext db, KommunemasterTjeneste tjeneste,
        IConfiguration konfig, IWebHostEnvironment miljo, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var mappe = KommunemasterMappe(konfig, miljo);
        // Bare filer i data/fasit/tjenester/kommune-mastere/avvik/, ved navn (ingen stier fra kallet).
        if (fil.Contains('/') || fil.Contains('\\') || fil.Contains("..") || !fil.EndsWith(".json", StringComparison.Ordinal))
            return Results.BadRequest(new { feil = "?fil= er et filnavn i data/fasit/tjenester/kommune-mastere/avvik/, for eksempel lf-avvik.json." });
        var sti = Path.Combine(mappe, "kommune-mastere", "avvik", fil);
        if (!File.Exists(sti)) return Results.BadRequest(new { feil = $"Fant ikke avviksfila ({sti})." });
        var fasit = KommunemasterTjeneste.Les(Path.Combine(mappe, KommunemasterTjeneste.Fasitfil));
        return Results.Ok(await tjeneste.AvvikAsync(fasit, KommunemasterTjeneste.LesAvvik(sti), skriv == true, bruker.Navn, ct));
    })
    .WithName("KommuneavvikImport")
    .WithSummary("Kommunale mastertjenester (docs/41 §5): lokale avvik (lokal forskrift, egne vilkår, egenbetaling, vertskommune, annet) fra en fil i " +
        "kommune-mastere/avvik/. Oppretter instansen ved behov. Tørrkjøring er standard, ?skriv=true skriver; idempotent.");

app.MapGet("/api/kommunetjenester/mastere/{id:guid}/dekning", async (Guid id, KommunemasterTjeneste tjeneste, CancellationToken ct) =>
        await tjeneste.DekningAsync(id, ct) is { } d ? Results.Ok(d) : Results.NotFound(new { feil = $"Ingen master med id '{id}'." }))
    .WithName("KommunemasterDekning")
    .WithSummary("Kommunale mastertjenester (docs/41): kommunene som har en instans av masteren, med antall skjema og avvikene.");

// [ENDRET, prosjekteierens avgjørelse 2026-12-25] ?gruppe= velger gruppen når virksomheten er medlem av flere (Oslo kommune: kommune og
// fylkeskommune); svaret har alle gruppene i «grupper».
app.MapGet("/api/kommunetjenester/kommuner/{virksomhetId:guid}", async (Guid virksomhetId, string? gruppe, KommunemasterTjeneste tjeneste, CancellationToken ct) =>
        await tjeneste.KommuneAsync(virksomhetId, ct, gruppe) is { } k ? Results.Ok(k) : Results.NotFound(new { feil = $"Ingen virksomhet med id '{virksomhetId}'." }))
    .WithName("KommunensTjenester")
    .WithSummary("Kommunale mastertjenester (docs/41): kommunens lovpålagte tjenester og tilleggstjenester (instansene), og hvor mange lovpålagte " +
        "mastere som gjelder kommunen uten egen instans. ?gruppe=kommune|fylkeskommune|statsforvalter velger gruppen når virksomheten er medlem av " +
        "flere (Oslo kommune er også medlem av fylkeskommunene, docs/42 §3); «grupper» sier hvilke.");

// [Ny, byggesaken 2026-12-25, docs/42] Felles mastertjenester for fylkeskommunene og statsforvalterne: data/fasit/tjenester/<nivå>-mastere.json og
// skjemaene i fsm-mastere/skjema-<nivå>.json (fra rapporten for skjemakoblingen). Rekkefølgen: POST /api/fasit/kantfil/import?fil=fsm-klager →
// kommunemasterne → fylkeskommune/mastere → statsforvalter/mastere → instanser. Tørrkjøring er standard (?skriv=true skriver); idempotent.
Masteroppsett? Gruppeoppsett(string niva) => niva is "fylkeskommune" or "statsforvalter" ? Masteroppsett.For(niva) : null;

app.MapPost("/api/gruppetjenester/{niva}/mastere", async (string niva, bool? skriv, HttpRequest request, RegelIdeDbContext db, GruppemasterTjeneste tjeneste,
        IConfiguration konfig, IWebHostEnvironment miljo, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        if (Gruppeoppsett(niva) is not { } o) return Results.BadRequest(new { feil = "Nivået er fylkeskommune eller statsforvalter." });
        var mappe = KommunemasterMappe(konfig, miljo);
        var fil = Path.Combine(mappe, o.Fasitfil);
        if (!File.Exists(fil)) return Results.BadRequest(new { feil = $"Fant ikke fasitfila ({fil})." });
        return Results.Ok(await tjeneste.MastereAsync(o, KommunemasterTjeneste.Les(fil), GruppemasterTjeneste.LesTillegg(fil), mappe, skriv == true, bruker.Navn, ct));
    })
    .WithName("GruppemastereImport")
    .WithSummary("Mastertjenester for fylkeskommunene eller statsforvalterne (docs/42): masterne og tilleggstypene fra <nivå>-mastere.json, statsforvalteren " +
        "som klageinstans på førsteinstansens master (tjeneste_premisser) og instansene for sentraliserte oppgaver. Tørrkjøring er standard, ?skriv=true skriver; idempotent.");

app.MapPost("/api/gruppetjenester/{niva}/instanser", async (string niva, bool? skriv, HttpRequest request, RegelIdeDbContext db, GruppemasterTjeneste tjeneste,
        IConfiguration konfig, IWebHostEnvironment miljo, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        if (Gruppeoppsett(niva) is not { } o) return Results.BadRequest(new { feil = "Nivået er fylkeskommune eller statsforvalter." });
        var mappe = KommunemasterMappe(konfig, miljo);
        var fil = Path.Combine(mappe, o.Fasitfil);
        var skjemafil = Path.Combine(mappe, "fsm-mastere", $"skjema-{o.Forvaltningsniva}.json");
        if (!File.Exists(fil) || !File.Exists(skjemafil)) return Results.BadRequest(new { feil = $"Fant ikke fasitfila ({fil}) eller skjemalista ({skjemafil})." });
        var fasit = KommunemasterTjeneste.Les(fil);
        var (direkte, grunn) = KommunemasterTjeneste.Presisjonsporten(Presisjonsregister.Standard, fasit.Presisjon);
        return Results.Ok(await tjeneste.InstanserAsync(o, fasit, GruppemasterTjeneste.LesTillegg(fil), KommunemasterTjeneste.LesSkjema(skjemafil), direkte, grunn,
            skriv == true, bruker.Navn, ct));
    })
    .WithName("GruppeinstanserFraSkjema")
    .WithSummary("Mastertjenester for fylkeskommunene eller statsforvalterne (docs/42): instans per virksomhet × master der virksomheten har skjema. Over " +
        "presisjonsterskelen kobles skjemaet direkte; ellers blir det et forslag. Sentraliserte oppgaver får ikke instans hos andre embeter. " +
        "Tørrkjøring er standard, ?skriv=true skriver; idempotent.");

// [Ny, oppdraget 2026-12-23, kilde 4, docs/40 §10] Ressursregisteret og skjemaoversikten i Altinn til handlinger, etter importplanen
// (data/fasit/skjema/import/altinn/importplan.json). Kjøres før skjemakoblingen for altinn_ressurs og altinn_skjemaoversikt.
app.MapPost("/api/eksterne-kilder/altinn/koble-til-handlinger", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, IConfiguration konfig,
        IWebHostEnvironment miljo, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var mappe = konfig["RegelIde:Skjemakobling:Mappe"]
            ?? Path.GetFullPath(Path.Combine(miljo.ContentRootPath, "..", "..", "data", "fasit", "skjema"));
        var planSti = Path.Combine(mappe, "import", "altinn", "importplan.json");
        if (!File.Exists(planSti)) return Results.BadRequest(new { feil = $"Fant ikke importplanen {planSti}." });
        var rapport = await new AltinnHandlingImport(db).KjorAsync(AltinnImportplan.Les(planSti),
            AltinnLovreferanser.Les(Path.Combine(mappe, "forarbeid")), skriv == true, ct);
        return Results.Ok(rapport);
    })
    .WithName("AltinnKobleTilHandlinger")
    .WithSummary("Kilde 4 (docs/40 §10): ressursregisteret og skjemaoversikten i Altinn til handlinger etter importplanen. Én handling per reelt " +
        "skjema; poster som finnes i en tidligere kilde, blir referanser på den handlingen. Tørrkjøring er standard, ?skriv=true skriver; idempotent.");

// [Ny, prosjekteierens avgjørelse 2026-12-08] Komplett aktørbilde for aktive statlige virksomheter fra Forvaltningsdatabasen (Sikt): utvalget fra
// uttaket bak «Lag tabell» (åpent), avstemming mot katalogen (a finnes, b mangler, c tvetydig), nye aktører og koblinger som maskinelle forslag i
// KI-sporet. Databasen er aldri hjemmel (CLAUDE.md §24). Tørrkjøring er standard; ?skriv=true skriver. Idempotent. Svarer Sikt ikke: 502.
app.MapPost("/api/ki-sporet/fdb-statlige", async (bool? skriv, DateOnly? dato, HttpRequest request, RegelIdeDbContext db,
        ForvaltningsdatabaseStatligeTjeneste tjeneste, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            return Results.Ok(await tjeneste.KjorAsync(skriv == true, bruker.Navn, dato, ct));
        }
        catch (FdbUtilgjengeligException ex)
        {
            return Results.Json(new { feil = ex.Message }, statusCode: StatusCodes.Status502BadGateway);
        }
    })
    .WithName("KiSporetFdbStatlige")
    .WithSummary("Aktive statlige virksomheter fra Forvaltningsdatabasen (docs/37 §9): utvalg (nasjonale organisasjoner og etater som er forvaltningsorgan), " +
        "avstemming mot katalogen (a/b/c), søk etter hjemmel for nye aktører i korpuset, og den andre veien. Med Sikts sitering. Tørrkjøring er " +
        "standard, ?skriv=true skriver maskinelle forslag; idempotent.");

// [Ny, prosjekteierens avgjørelse 2026-12-10, docs/37 §11.6 punkt 2] Enheter i gruppe (grunnenhet 21) som klasse med medlemmer, slik statsforvalterne er
// modellert: klassen, nye aktører, koblinger og M medlem_av som maskinelle forslag. Databasen er aldri hjemmel. Tørrkjøring er standard; idempotent.
app.MapPost("/api/ki-sporet/fdb-grupper", async (bool? skriv, DateOnly? dato, HttpRequest request, RegelIdeDbContext db,
        ForvaltningsdatabaseGrupperTjeneste tjeneste, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            return Results.Ok(await tjeneste.KjorAsync(skriv == true, bruker.Navn, dato, ct));
        }
        catch (FdbUtilgjengeligException ex)
        {
            return Results.Json(new { feil = ex.Message }, statusCode: StatusCodes.Status502BadGateway);
        }
    })
    .WithName("KiSporetFdbGrupper")
    .WithSummary("Enheter i gruppe i Forvaltningsdatabasen (docs/37 §11.6 punkt 2): hver gruppe med medlemmer avstemmes mot katalogen, og en gruppe med minst " +
        "to egne aktører blir en klasse med M medlem_av fra hver aktør. Med Sikts sitering. Første kall slår opp hver enhet hos Sikt og tar minutter. " +
        "Tørrkjøring er standard, ?skriv=true skriver maskinelle forslag; idempotent.");

// [Ny, prosjekteierens avgjørelse 2026-12-10, docs/37 §11.6 punkt 3] Etat og hovedkontor som to aktører, med R ledes_av fra etaten til hovedkontoret, som
// maskinelle forslag. Lovkoblingene flyttes ikke. Tørrkjøring er standard; idempotent.
app.MapPost("/api/ki-sporet/fdb-etat-hovedkontor", async (bool? skriv, DateOnly? dato, HttpRequest request, RegelIdeDbContext db,
        ForvaltningsdatabaseEtatHovedkontorTjeneste tjeneste, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            return Results.Ok(await tjeneste.KjorAsync(skriv == true, bruker.Navn, dato, ct));
        }
        catch (FdbUtilgjengeligException ex)
        {
            return Results.Json(new { feil = ex.Message }, statusCode: StatusCodes.Status502BadGateway);
        }
    })
    .WithName("KiSporetFdbEtatHovedkontor")
    .WithSummary("Etat og hovedkontor i Forvaltningsdatabasen (docs/37 §11.6 punkt 3): begge blir aktører, og etaten ledes av hovedkontoret (R ledes_av). " +
        "Med Sikts sitering. Tørrkjøring er standard, ?skriv=true skriver maskinelle forslag; idempotent.");
app.MapPost("/api/ki-sporet/fdb-juristrettinger", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, ForvaltningsdatabaseJuristrettinger tjeneste,
        CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        return Results.Ok(await tjeneste.KjorAsync(skriv == true, bruker.Navn, ct));
    })
    .WithName("KiSporetFdbJuristrettinger")
    .WithSummary("Navneformene som juristrunden på fdb-statlige rettet (docs/37 §11.8): term og hjemmel der termen står ordrett, som tekstfunn. " +
        "Tørrkjøring er standard, ?skriv=true skriver; idempotent.");

app.MapGet("/api/virksomheter/{id:guid}/omrade-tilhorighet", async (Guid id, OmradeTilhorighetTjeneste tjeneste, CancellationToken ct) =>
    {
        var svar = await tjeneste.ForVirksomhetAsync(id, ct);
        return svar is null
            ? Results.NotFound(new { feil = $"Ingen virksomhet med id '{id}'." })
            : Results.Ok(VirksomhetTilhorighetDto.Fra(svar));
    })
    .WithName("HentVirksomhetOmradeTilhorighet")
    .WithSummary("Issue #390 AK 1 — for en aktør med eget territorium (kommunen): fylke, tingrett, rettssted, lagsogn, lagdømme, " +
        "lagmannsrett, statsforvalter, helseregion, RHF, valgkrets og klasser, avledet via territoriekanten. Hvert svar har premissene i " +
        "kjedens rekkefølge og det svakeste premisset; kunnskapsstatusen er aldri sterkere enn det (docs/33 §4.6).");

// [Ny, issue #418, Johanns avgjørelser (a) og (b) 2026-10-29] «Hvilken kompetanse har Alta kommune?» — også den som følger av at kommunen
// er medlem av klassen «kommune» eller har en rolle (lokal barnehagemyndighet). Avledet, ikke lagret; aldri sterkere enn premissene.
app.MapGet("/api/virksomheter/{id:guid}/kompetanse-via-klasse", async (Guid id, KompetanseViaKlasseTjeneste tjeneste, CancellationToken ct) =>
    {
        var svar = await tjeneste.ForVirksomhetAsync(id, ct);
        return svar is null
            ? Results.NotFound(new { feil = $"Ingen virksomhet med id '{id}'." })
            : Results.Ok(KompetanseViaKlasseDto.Fra(svar));
    })
    .WithName("HentKompetanseViaKlasse")
    .WithSummary("Issue #418 — K-kantene fra (retning har) eller til (retning overfor) klassene aktøren er medlem av (utledet eller registrert, " +
        "også klasse i klasse) og rollene aktøren eller klassene har (I). Hvert treff har premissene (medlemskap, rolleinnehav, K-kanten) og " +
        "det svakeste premisset; kunnskapsstatusen er aldri sterkere enn det (docs/33 §4.6). Hull: klasser med K uten avgjort medlemskap.");

// [Ny, issue #355 AC4, Johanns beslutning 4 2026-10-09, docs/32 S6] «Hvem er ankeinstans for X tingrett?» — AVLEDET: K overprøving/anke
// fra lagmannsretten til tingretten (klassen), avgrenset til eget lagdømme, paret via tingrett → lagsogn → lagdømme (#345). Paret lagres
// ikke. Ved flere kandidater velges ingen.
app.MapGet("/api/virksomheter/{id:guid}/ankeinstans", async (Guid id, OmradeOppslagTjeneste tjeneste, CancellationToken ct) =>
    {
        var svar = await tjeneste.AnkeinstansAsync(id, ct);
        return svar is null
            ? Results.NotFound(new { feil = $"Ingen virksomhet med id '{id}'." })
            : Results.Ok(AnkeinstansDto.Fra(svar));
    })
    .WithName("HentAnkeinstans")
    .WithSummary("Issue #355 AC4 — ankeinstansen for en domstol, avledet fra K overprøving/anke-kantene (direkte, via registrert " +
        "medlemskap eller fra en klasse uten registrert medlemskap — med hull) og domstolens områder (ansvarsområde, lagsogn, lagdømme). " +
        "status = entydig | ikke_entydig | mangler; ved flere kandidater velges ingen.");

// [ENDRET, issue #311] Tynn lesefasade over M-/I-kanter fra virksomheten — se MyndighetstildelingDto.
// Nettside-eksporten leser den; frontend bruker /api/strukturkanter.
app.MapGet("/api/virksomheter/{id:guid}/myndighetstildelinger", async (Guid id, bool? gjeldende, StrukturkantTjeneste tjeneste,
        RegelIdeDbContext db, CancellationToken ct) =>
    {
        var kanter = await db.Strukturkanter
            .Where(k => (k.Kategori == Strukturkanter.Medlemskap || k.Kategori == Strukturkanter.Rolleinnehav)
                        && k.FraVirksomhetId == id && k.TilBegrepId != null && k.HjemmelRettskildeId != null)
            .OrderBy(k => k.OpprettetTidspunkt).ToListAsync(ct);
        if (gjeldende == true) kanter = await tjeneste.FiltrerGjeldendeAsync(kanter, ct);
        return Results.Ok(kanter.Select(MyndighetstildelingDto.FraKant));
    })
    .WithOpenApi()
    .WithName("HentMyndighetstildelingerForVirksomhet")
    .WithSummary("[Lesefasade, issue #311] M-/I-kanter fra denne virksomheten til et begrep, i myndighetstildelingens " +
        "gamle form (for nettside-eksporten). ?gjeldende=true filtrerer på gyldighet (docs/29 §Del B).");

// [Ny, navneform-kjede-runden, 2026-09-08] «Where used» for én virksomhet — se
// VirksomhetWhereUsedTjeneste for hvorfor dette er ETT samlet oppslag og ikke ett kall per navneform,
// og for hvorfor virksomhetsrelasjoner bevisst IKKE er med (de vises allerede i sin helhet).
app.MapGet("/api/virksomheter/{id:guid}/where-used", async (Guid id, VirksomhetWhereUsedTjeneste tjeneste, CancellationToken ct) =>
        Results.Ok(VirksomhetWhereUsedDto.FraResultat(await tjeneste.HentAsync(id, ct))))
    .WithOpenApi()
    .WithName("HentVirksomhetWhereUsed")
    .WithSummary("Hvor er denne virksomheten koblet inn: hvilke rettskildetekster navneformene hennes er " +
        "tagget i, og hvilket gruppebegrep hver myndighetstildeling gjelder.")
    .WithDescription("[Ny, navneform-kjede-runden] Bulk-oppslag: ett kall dekker ALLE virksomhetens " +
        "navneformer, i stedet for ett /api/begreper/{id}/taggede-forekomster-kall per navneform (N+1). " +
        "Samme bulk-prinsipp som /api/rettskilder/hjemmelrelasjoner (issue #193). Forutsetter at en " +
        "'virksomhet'-taggs RefId peker på NAVNEFORMEN — se TekstTaggEntitet.RefId.");

app.MapGet("/api/virksomheter/{id:guid}/rettskilder-ansvarlig-for", async (Guid id, RettskildeRepository repo) =>
        Results.Ok((await repo.RettskilderAnsvarligForAsync(id)).Select(RettskildeSammendrag.FraEntitet)))
    .WithOpenApi()
    .WithName("HentRettskilderAnsvarligForVirksomhet")
    .WithSummary("Lister GJELDENDE lover/forskrifter der AnsvarligDepartement (Lovdatas eget 'ministry'-" +
        "metadatafelt) eksakt (case-insensitivt) matcher denne virksomhetens navn (departement-" +
        "virksomhet-lenke, 2026-08-30). Ingen fuzzy-matching — en virksomhet uten navnetreff i noen " +
        "rettskildes AnsvarligDepartement gir tom liste, ikke en feil.");

// [Ny, fastsatt-av-runden, 2026-09-10, issue #215] Motstykket til «ansvarlig for» over, og et annet
// spørsmål: Kunnskapsdepartementet har departementsansvaret for NTNUs ph.d.-forskrift, NTNU har
// FASTSATT den. Begge er sanne samtidig, og forskriften er fortsatt delt/nasjonal.
app.MapGet("/api/virksomheter/{id:guid}/rettskilder-fastsatt-av", async (Guid id, RettskildeRepository repo, CancellationToken ct) =>
        Results.Ok((await repo.RettskilderFastsattAvAsync(id, ct)).Select(RettskildeSammendrag.FraEntitet)))
    .WithOpenApi()
    .WithName("HentRettskilderFastsattAvVirksomhet")
    .WithSummary("Lister GJELDENDE rettskilder der «Fastsatt av»-frasen i hjemmelslinja peker på denne " +
        "virksomheten — matchet mot registernavnet OG virksomhetens navneformer (issue #215). Ingen " +
        "fuzzy-matching: et organnavn uten treff gir tom liste, ikke en feil.");

// [ENDRET, issue #311] Tynn lesefasade over M-/I-kanter (virksomhet → dette begrepet) — se
// MyndighetstildelingDto. Brukes av nettside-eksporten.
app.MapGet("/api/gruppebegrep/{id:guid}/tildelinger", async (Guid id, bool? gjeldende, StrukturkantTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var kanter = await db.Strukturkanter
            .Where(k => (k.Kategori == Strukturkanter.Medlemskap || k.Kategori == Strukturkanter.Rolleinnehav)
                        && k.TilBegrepId == id && k.FraVirksomhetId != null && k.HjemmelRettskildeId != null)
            .OrderBy(k => k.OpprettetTidspunkt).ToListAsync(ct);
        if (gjeldende == true) kanter = await tjeneste.FiltrerGjeldendeAsync(kanter, ct);
        return Results.Ok(kanter.Select(MyndighetstildelingDto.FraKant));
    })
    .WithOpenApi()
    .WithName("HentMyndighetstildelingerForGruppeBegrep")
    .WithSummary("Lister hvilke virksomheter et gruppebegrep er tildelt til, og under hvilke hjemler. " +
        "?gjeldende=true filtrerer bort tildelinger som ikke er gjeldende akkurat nå (docs/29 §Del B).");

// ---------- Gruppemedlemskap: «gruppe av gruppe» (issue #164) ----------
// [Ny, gruppemedlemskap-runden, 2026-09-08] Det YTTERSTE nivået i gruppehierarkiet: en gruppe kan
// selv være medlem av en gruppe. Nivået under — gruppe → konkret virksomhet — er
// /api/myndighetstildelinger over. [ENDRET, issue #311] Begge nivåene er nå M-kanter i strukturkanter.

// [FJERNET, issue #311] POST /api/gruppemedlemskap, POST /api/gruppemedlemskap/{id}/godkjenn og
// DELETE /api/gruppemedlemskap/{id} — gruppe-av-gruppe er en M-kant begrep → begrep: POST /api/strukturkanter,
// /api/strukturkanter/{id}/godkjenn|avvis. Sykelsjekken (issue #164) står i StrukturkantTjeneste.

// [ENDRET, issue #311] Tynne lesefasader over M-kanter begrep → begrep (nettside-eksporten leser dem).
app.MapGet("/api/gruppebegrep/{id:guid}/medlemsgrupper", async (Guid id, RegelIdeDbContext db, CancellationToken ct) =>
        Results.Ok((await db.Strukturkanter
                .Where(k => k.Kategori == Strukturkanter.Medlemskap && k.TilBegrepId == id && k.FraBegrepId != null
                            && k.HjemmelRettskildeId != null)
                .OrderBy(k => k.OpprettetTidspunkt).ToListAsync(ct))
            .Select(GruppeMedlemskapDto.FraKant)))
    .WithOpenApi()
    .WithName("HentMedlemsgrupperForGruppeBegrep")
    .WithSummary("Gruppene som er MEDLEM av dette gruppebegrepet — ett nivå ned, ikke transitivt. " +
        "Tom liste for et gruppebegrep som bare har konkrete virksomheter som medlemmer.");

app.MapGet("/api/gruppebegrep/{id:guid}/overordnede-grupper", async (Guid id, RegelIdeDbContext db, CancellationToken ct) =>
        Results.Ok((await db.Strukturkanter
                .Where(k => k.Kategori == Strukturkanter.Medlemskap && k.FraBegrepId == id && k.TilBegrepId != null
                            && k.HjemmelRettskildeId != null)
                .OrderBy(k => k.OpprettetTidspunkt).ToListAsync(ct))
            .Select(GruppeMedlemskapDto.FraKant)))
    .WithOpenApi()
    .WithName("HentOverordnedeGrupperForGruppeBegrep")
    .WithSummary("Gruppene dette gruppebegrepet selv er MEDLEM av — motsatt retning av /medlemsgrupper.");

// [Ny, issue #384, Johanns beslutning 2026-10-16] Medlemmene av en klasse med UTLEDET medlemskap («kommune»), regnet ut av områderegisteret
// hver gang — de lagres ikke som M-kanter. Hvert medlemskap har kunnskapsstatus avledet og territoriekanten som premiss; kommuner som ikke
// kunne gjøres til medlem, står i «hull».
app.MapGet("/api/gruppebegrep/{id:guid}/utledet-medlemskap", async (Guid id, KlassemedlemskapTjeneste klassemedlemskap, CancellationToken ct) =>
        await klassemedlemskap.UtledAsync(id, ct: ct) is { } m
            ? Results.Ok(m)
            : Results.NotFound(new { feil = $"Begrepet '{id}' er ikke en klasse med utledet medlemskap — medlemskapet er registrert (M-kanter)." }))
    .WithOpenApi()
    .WithName("HentUtledetMedlemskap")
    .WithSummary("Issue #384 — medlemmene av en klasse med medlemskapsregel (klassen «kommune»: kommunene i områderegisteret med sitt " +
        "rettssubjekt), med premiss per medlem og hullene. Beregnet, ikke lagret.");

// [Ny, issue #442, Johanns avgjørelse 2026-11-05] Grunnlaget for en klasse: hjemmel, medlemsregel eller begge. «Klasser må ha minst hjemmel eller
// medlemsregel, og kan ha begge»; hullet vises bare når begge mangler.
app.MapGet("/api/klasser/{id:guid}/grunnlag", async (Guid id, KlassemedlemskapTjeneste klassemedlemskap, CancellationToken ct) =>
        await klassemedlemskap.GrunnlagAsync(id, ct) is { } g
            ? Results.Ok(g)
            : Results.NotFound(new { feil = $"Begrepet '{id}' er ikke en gjeldende klasse." }))
    .WithOpenApi()
    .WithName("HentKlassegrunnlag")
    .WithSummary("Issue #442 — klassens hjemmel og medlemsregel med kilde, og status begge | hjemmel | medlemsregel | mangler.");

// [Ny, issue #442] Skrivingen for klassene fylkeskommune og departement. Tørrkjøring er standard (samme arbeid i en transaksjon som rulles
// tilbake, så tallene er de skrivingen gir). Alt nytt er forslag; en ny kjøring skriver ingenting (idempotent). Kjøres av hovedøkta etter fletting.
app.MapPost("/api/klasser/fylkeskommune-departement", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, KlasseoppsettTjeneste tjeneste,
        CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            return Results.Ok(await tjeneste.KjorAsync(skriv ?? false, bruker.Navn, ct));
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("KlasserFylkeskommuneDepartement")
    .WithSummary("Issue #442 — klassene fylkeskommune (kl. § 2-1 første ledd, medlemsregel etter § 3-1) og departement (medlemsregel, " +
        "organiseringsvedtakene), 14 territoriekanter fylkeskommune → fylke (§ 3-1 første ledd, navneregelen i fjerde ledd), medlemskanter for " +
        "departementene uten oppretterkant (navnevedtaket eller kgl.res. utenfor korpus, fortolkning), og arkivering av klassen «kommunene». " +
        "Alt som forslag. ?skriv=true skriver; uten er det en tørrkjøring.");

// [Ny, issue #463] Skrivingen for Norge og staten. Tørrkjøring er standard (samme arbeid i en transaksjon som rulles tilbake). Alt nytt er
// forslag; en ny kjøring skriver ingenting (faste id-er). Krever klassen «departement» fra #442 for kantene departement → staten. Kjøres av
// hovedøkta etter fletting.
app.MapPost("/api/norge-staten", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, NorgeStatenTjeneste tjeneste, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            return Results.Ok(await tjeneste.KjorAsync(skriv ?? false, bruker.Navn, ct));
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("NorgeOgStaten")
    .WithSummary("Issue #463 — området Norge (rike, Grl. § 1 første ledd), Norge består av fylkene (kl. § 2-1 første ledd, fortolkning) og " +
        "Svalbard (svalbardloven § 1), aktøren staten med navneformen «staten» (ordsperre) og aktørtypen rettssubjekt (fortolkning, tvl. § 2-1), " +
        "og G har_organ fra hvert departement til staten («er organ for staten», avledet, premiss = medlemskapet i klassen departement). Alt som forslag. ?skriv=true skriver; " +
        "uten er det en tørrkjøring.");

// [Ny, issue #486] Statsrådet som organ og en tagg per forekomst av «regjeringen» etter ordlydsreglene (resten som slutning). Tørrkjøring er
// standard (samme arbeid i en transaksjon som rulles tilbake), alt nytt er forslag, og en ny kjøring skriver ingenting. Krever staten fra #463
// for G har_organ. Kjøres av hovedøkta etter fletting.
app.MapPost("/api/regjeringen", async (bool? skriv, bool? medForekomster, HttpRequest request, RegelIdeDbContext db, RegjeringenTjeneste tjeneste,
        CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var r = await tjeneste.KjorAsync(skriv ?? false, bruker.Navn, ct);
            return Results.Ok(medForekomster == false ? r with { Forekomster = [] } : r);
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("Regjeringen")
    .WithSummary("Issue #486 — organet statsrådet (Grl. § 12 første ledd og § 15, G har_organ → staten), den generiske navneformen «regjeringen» og " +
        "en tagg per forekomst med forekomstbinding etter ordlydsreglene (fremmed stat, generisk konvensjonsstat, ikke aktør, rollen statsråd, funksjonen, " +
        "«Regjeringens res.» = Kongen i statsråd); resten som slutning uten referent. Alt som forslag. ?skriv=true skriver; uten er det en tørrkjøring. " +
        "?medForekomster=false utelater lista per forekomst.");

// [Ny, Refs #486 PR 2, prosjekteierens avgjørelse 2026-11-25] En tagg per forekomst av «statsråd» (alle bøyninger) etter ordlydsreglene: Kongen i
// statsråd («vedtak i statsråd»), organet statsrådet, rollen statsråd, ikke aktør (lovtittel), generisk konvensjonsstat; resten som slutning.
// Tørrkjøring er standard, alt nytt er forslag, og en ny kjøring skriver ingenting. Krever statsrådet og rollebegrepet fra POST /api/regjeringen.
// Kjøres av hovedøkta etter fletting.
app.MapPost("/api/statsrad", async (bool? skriv, bool? medForekomster, HttpRequest request, RegelIdeDbContext db, StatsradTjeneste tjeneste,
        CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var r = await tjeneste.KjorAsync(skriv ?? false, bruker.Navn, ct);
            return Results.Ok(medForekomster == false ? r with { Forekomster = [] } : r);
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("Statsrad")
    .WithSummary("Refs #486 — den generiske navneformen «statsråd» og en tagg per forekomst med forekomstbinding etter ordlydsreglene (Kongen i statsråd, " +
        "organet statsrådet, rollen statsråd, ikke aktør, generisk konvensjonsstat); resten som slutning uten referent. Alt som forslag. ?skriv=true " +
        "skriver; uten er det en tørrkjøring. ?medForekomster=false utelater lista per forekomst.");

// [Ny, issue #463] Målingen av ordsperren over hele korpuset (bare lesing): forekomstene før og etter at bindestrek rett foran sluttet å være
// ordgrense, og hvor mange hver grunn sperrer. [ENDRET, Refs #486] Også «statsråd» (ikke rollen) og «statsrådet» (ikke organet).
app.MapGet("/api/ordsperre/maling", async (string? term, RegelIdeDbContext db, CancellationToken ct) =>
        Ordsperrer.HarSperre(term ?? Ordsperrer.Staten)
            ? Results.Ok(await OrdsperreMaling.MalAsync(db, term ?? Ordsperrer.Staten, ct))
            : Results.BadRequest(new { feil = $"«{term}» har ingen ordsperre. Bare {string.Join(", ", Ordsperrer.Termer.Select(t => $"«{t}»"))} har det." }))
    .WithOpenApi()
    .WithName("OrdsperreMaling")
    .WithSummary("Issue #463 og Refs #486 — ordsperren for «staten», «statsråd» eller «statsrådet» (?term=) målt over korpuset: forekomster med gammel " +
        "og ny ordgrense, sperret per grunn, og det som gjelder.");

// [FJERNET, issue #311] VirksomhetRelasjon-endepunktene (GET/POST /api/virksomheter/{id}/relasjoner,
// POST /api/virksomhet-relasjoner/{id}/godkjenn, DELETE /api/virksomhet-relasjoner/{id}). Relasjoner er
// R-kanter: GET /api/strukturkanter?virksomhetId=…&kategori=R, POST /api/strukturkanter, og
// /api/strukturkanter/{id}/godkjenn|avvis / DELETE /api/strukturkanter/{id}. Ingen frontend- eller
// nettside-kode leser dem lenger (målt med grep 2026-10-07), så de er fjernet, ikke gjort til fasader.

var virksomhetKandidater = app.MapGroup("/api/virksomhet-kandidater").WithOpenApi();

virksomhetKandidater.MapGet("/", async (Guid? virksomhetId, Guid? rettskildeId, string? status,
        VirksomhetKandidatTjeneste register, CancellationToken ct) =>
    {
        // Gammel standard beholdt for eksisterende kallere (VirksomhetDetalj.tsx sin godkjenn/avvis-
        // widget) som aldri sender ?status: utelatt/tom betyr fortsatt "kun Venter", ikke "alle".
        // "Alle" er en egen, eksplisitt verdi kandidatliste-UI-et sender når status-filteret er av —
        // se docs/20 §2.6 vs. kravspek §4.2 pkt. 3s krav om et fullt filtrerbart listevisning.
        var effektivStatus = string.IsNullOrEmpty(status) ? "Venter" : status;
        var filter = effektivStatus == "Alle" ? null : effektivStatus;
        return Results.Ok((await register.ListerAsync(virksomhetId, rettskildeId, filter, ct)).Select(VirksomhetKandidatDto.FraEntitet));
    })
    .WithName("HentVirksomhetKandidater")
    .WithSummary("Kandidatliste (kravspek §4.2 pkt. 3) — valgfritt filtrert på virksomhet/rettskilde/status. " +
        "status utelatt = kun 'Venter' (arbeidskø-standard, docs/20 §2.6); status='Alle' = ingen statusfilter.");

virksomhetKandidater.MapPost("/", async (HttpRequest request, VirksomhetKandidatRequest body,
        VirksomhetKandidatTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var kandidat = await register.OpprettEllerFinnAsync(
                body.VirksomhetId, body.RettskildeId, body.NodeEid, body.StartOffset, body.EndOffset, bruker.Navn, ct);
            return Results.Created($"/api/virksomhet-kandidater/{kandidat.Id}", VirksomhetKandidatDto.FraEntitet(kandidat));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OpprettVirksomhetKandidat")
    .WithSummary("Idempotent — samme (virksomhet, rettskilde, node, startOffset) gir samme rad tilbake uansett status, ikke et duplikat.");

virksomhetKandidater.MapPost("/sveip", async (HttpRequest request, SveipVirksomhetKandidaterRequest body,
        VirksomhetKandidatSveipTjeneste sveip, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var resultat = await sveip.SveipAsync(body.VirksomhetId, bruker.Navn, ct);
            return Results.Ok(new SveipVirksomhetKandidaterResultatDto(resultat.AntallTreffFunnet, resultat.AntallNyeKandidater));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("SveipVirksomhetKandidater")
    .WithSummary("Kravspek §4.2 pkt. 1/2 — tekstsøk gjennom alle rettskilde-noder etter virksomhetens " +
        "navneform-begrep, legger treff i kandidatkøen med status 'Venter'. Idempotent (kjør flere ganger uten duplikater).");

virksomhetKandidater.MapPost("/{id:guid}/godkjenn", async (Guid id, HttpRequest request,
        VirksomhetKandidatTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var oppdatert = await register.GodkjennAsync(id, bruker.Navn, bruker.VirksomhetId, ct);
            return oppdatert is null ? Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." }) : Results.Ok(VirksomhetKandidatDto.FraEntitet(oppdatert));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("GodkjennVirksomhetKandidat")
    .WithSummary("Oppretter en ekte TekstTagg (kind='begrep', RefId=navneform-Begrep) i tillegg til å sette status.");

virksomhetKandidater.MapPost("/{id:guid}/avvis", async (Guid id, HttpRequest request,
        VirksomhetKandidatTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var oppdatert = await register.AvvisAsync(id, bruker.Navn, ct);
            return oppdatert is null ? Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." }) : Results.Ok(VirksomhetKandidatDto.FraEntitet(oppdatert));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("AvvisVirksomhetKandidat");

virksomhetKandidater.MapPost("/godkjenn-batch", async (HttpRequest request, VirksomhetKandidatBatchRequest body,
        VirksomhetKandidatTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var rader = new List<VirksomhetKandidatBatchRadDto>();
        foreach (var id in body.Ider)
        {
            try
            {
                var oppdatert = await register.GodkjennAsync(id, bruker.Navn, bruker.VirksomhetId, ct);
                rader.Add(oppdatert is null
                    ? new VirksomhetKandidatBatchRadDto(id, false, $"Ingen kandidat med id '{id}'.", null)
                    : new VirksomhetKandidatBatchRadDto(id, true, null, VirksomhetKandidatDto.FraEntitet(oppdatert)));
            }
            catch (ArgumentException ex)
            {
                rader.Add(new VirksomhetKandidatBatchRadDto(id, false, ex.Message, null));
            }
        }
        return Results.Ok(new VirksomhetKandidatBatchResultatDto(rader));
    })
    .WithName("GodkjennVirksomhetKandidaterBatch")
    .WithSummary("Massegodkjenning (kravspek §4.2 pkt. 4) — server-side batch med per-rad-feilhåndtering, ikke N separate kall.");

virksomhetKandidater.MapPost("/avvis-batch", async (HttpRequest request, VirksomhetKandidatBatchRequest body,
        VirksomhetKandidatTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var rader = new List<VirksomhetKandidatBatchRadDto>();
        foreach (var id in body.Ider)
        {
            try
            {
                var oppdatert = await register.AvvisAsync(id, bruker.Navn, ct);
                rader.Add(oppdatert is null
                    ? new VirksomhetKandidatBatchRadDto(id, false, $"Ingen kandidat med id '{id}'.", null)
                    : new VirksomhetKandidatBatchRadDto(id, true, null, VirksomhetKandidatDto.FraEntitet(oppdatert)));
            }
            catch (ArgumentException ex)
            {
                rader.Add(new VirksomhetKandidatBatchRadDto(id, false, ex.Message, null));
            }
        }
        return Results.Ok(new VirksomhetKandidatBatchResultatDto(rader));
    })
    .WithName("AvvisVirksomhetKandidaterBatch")
    .WithSummary("Masseavvisning (kravspek §4.2 pkt. 4) — server-side batch med per-rad-feilhåndtering.");

virksomhetKandidater.MapDelete("/{id:guid}", async (Guid id, VirksomhetKandidatTjeneste register, CancellationToken ct) =>
    {
        try
        {
            return await register.HardslettAvvistAsync(id, ct) ? Results.NoContent() : Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("HardslettAvvistVirksomhetKandidat")
    .WithSummary("Kun 'Avvist'-rader kan hardslettes (docs/20 §2.6) — et eksplisitt unntak fra husstilens vanlige mykslette-mønster.");

virksomhetKandidater.MapDelete("/", async (Guid? virksomhetId, Guid? rettskildeId, string? status,
        VirksomhetKandidatTjeneste register, CancellationToken ct) =>
    {
        try
        {
            var antallSlettet = await register.HardslettAlleAvvisteAsync(virksomhetId, rettskildeId, status, ct);
            return Results.Ok(new HardslettVirksomhetKandidaterResultatDto(antallSlettet));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("HardslettAlleAvvisteVirksomhetKandidater")
    .WithSummary("Massehardsletting, valgfritt filtrert på virksomhet/rettskilde (samme filterparametre som GET /) — " +
        "KUN 'Avvist'-rader rammes, uansett filter (docs/20 §2.6). 'Venter'/'Godkjent' er eksplisitt utelukket " +
        "(status-parameteren aksepterer derfor kun utelatt eller 'Avvist', ellers 400) — se " +
        "VirksomhetKandidatTjeneste.HardslettAlleAvvisteAsync for hvorfor 'Godkjent' ikke kan hardslettes " +
        "(en ekte tekst-tagg som ikke kan fjernes i etterkant).");

// ---------- KI-oppdagelse av virksomheter/grupper/roller/relasjoner (issue #285) ----------
// TILLEGG til det deterministiske navnekandidat-sveipet under, IKKE en erstatning — se
// VirksomhetOgGruppeKiOppdagelseTjenestes klassekommentar for hele arkitekturresonnementet.

app.MapPost("/api/ki-oppdagelse/kjor", async (HttpRequest request, KiOppdagelseRequest body,
        VirksomhetOgGruppeKiOppdagelseTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        if (body.RettskildeIder.Count == 0)
        {
            return Results.BadRequest(new { feil = "Minst én rettskilde må velges. Ingen gjettet fallback." });
        }
        try
        {
            var kandidater = new List<KiOppdagelseKandidatUtfallDto>();
            var meldinger = new List<string>();
            int? inputTokensSum = null, outputTokensSum = null;
            foreach (var rettskildeId in body.RettskildeIder)
            {
                var resultat = await tjeneste.KjorOppdagelseAsync(rettskildeId, bruker.Navn, ct);
                kandidater.AddRange(resultat.Kandidater.Select(KiOppdagelseKandidatUtfallDto.FraUtfall));
                if (resultat.Melding is not null) meldinger.Add(resultat.Melding);
                if (resultat.InputTokens is { } i) inputTokensSum = (inputTokensSum ?? 0) + i;
                if (resultat.OutputTokens is { } o) outputTokensSum = (outputTokensSum ?? 0) + o;
            }
            return Results.Ok(new KiOppdagelseSamletResultatDto(kandidater, inputTokensSum, outputTokensSum, meldinger));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("KjorKiOppdagelse")
    .WithSummary("Issue #285 AC1/AC2 — kjører KI-agenten mot hver oppgitt rettskildes faktiske, allerede " +
        "importerte tekst (én om gangen internt), og foreslår virksomhet-/gruppekandidater + evt. " +
        "rolle/relasjon/gruppe-av-gruppe der KI-en finner et EKSPLISITT og entydig forankret treff. " +
        "Skriver ALDRI 'validert' direkte — se KiOppdagelseKandidatUtfallDto for hva som ble/ikke ble opprettet.");

app.MapGet("/api/ki-oppdagelse/ko", async (StrukturkantTjeneste tjeneste, CancellationToken ct) =>
        // Issue #285 AC6 — «vis disse i en egen fane/kø, IKKE blandet med menneske-opprettede rader uten
        // markering»: KUN kanter med Status == "foreslatt_av_ai". [ENDRET, issue #311] Én tabell i stedet for
        // tre; versjonen er kantens OppdagelsesKilde (før: slått opp i Proveniens per entitetstype).
        Results.Ok((await tjeneste.HentForslagAsync(ct)).Select(v => new KiForslagKoRadDto(
            v.Kategori, v.Id, v.Visningstekst + (v.Polaritet == "negativ" ? " (negativ)" : ""), v.OppdagelsesKilde))))
    .WithOpenApi()
    .WithName("HentKiForslagKo")
    .WithSummary("Issue #285 AC6 / #311 — alle ventende (Status='foreslatt_av_ai') strukturkanter, uansett " +
        "kategori, som én liste. Navnekandidat-forslagene selv (kategori virksomhet/gruppe) " +
        "vises i den EKSISTERENDE /api/navnekandidater-køen, filtrert på oppdagelsesKilde='ki-fri-sveip'.");

// ---------- Navnekandidater — oppdagelse av egennavn/juridiske aktører (docs/13-backlog.md §9) ----------
// Komplementær til /api/virksomhet-kandidater over: DEN er en bekreftelsesmekanisme (krever en
// allerede kjent navneform), DENNE er en oppdagelsesmekanisme (ren regex-mønstergjenkjenning, foreslår
// helt nye navn). Se NavnekandidatOppdagelseTjeneste for hele resonnementet.

// ------------------------------------------------------------ [Ny, issue #378 B] Generiske navneformer og bindinger
// ---------------------------------------------------------------- [Ny, issue #385 «aktøridentitet», Johann 2026-10-16]
// Aktørens identitet og primærnavn kommer fra rettskildene; orgnr og registernavn er attributter. Alt maskinen finner, er FORSLAG som et
// menneske godkjenner. Se AktoridentitetTjeneste.

// [Ny, issue #395, 2026-10-23] Organiseringskildene: disposisjonstyper (del 1), Lovtidend avd. I som korpuskilde (del 2) og
// departementenes livsløp (del 3). Alle tre er brukerutløste (ingen oppstartsjobb, CLAUDE.md §4), har tørrkjøring som standard og
// skriver bare forslag der de skriver til modellen. Se docs/08 §Lovtidend og docs/33 §5.9.
app.MapPost("/api/rettskilder/disposisjonstyper/klassifiser", async (bool? skriv, bool? medRader, Guid? rettskildeId, HttpRequest request,
        RegelIdeDbContext db, DisposisjonstypeTjeneste tjeneste, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            return Results.Ok(await tjeneste.KlassifiserAsync(skriv ?? false, rettskildeId, medRader ?? false, bruker.Navn, ct));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("KlassifiserDisposisjonstyper")
    .WithSummary("Issue #395 del 1 — klassifiserer delte, gjeldende lover og forskrifter etter disposisjonstype (oppretting, navneendring, " +
        "nedleggelse, omorganisering, overforing_ressortfordeling, delegering, instruks, ikrafttredelse, regulering): tittel først, mønster på " +
        "innholdet der tittelen ikke avgjør. Ingen treff = uklassifisert. ?skriv=true lagrer (erstatter bare maskinens egne rader); " +
        "?medRader=true tar med treffene per kilde.");

// [Ny, issue #446 PR 1, prosjekteierens avgjørelse 2026-11-25] Vedtaksformen (rent endrings-, ikrafttredelses- eller opphevingsvedtak, blandet,
// selvstendig, ukjent), ikraftstatusen og rollen per ledd. Tørrkjøring er standard. Skriver ikke rent_endringsvedtak (PR 2).
app.MapPost("/api/rettskilder/vedtaksform/klassifiser", async (bool? skriv, bool? medRader, bool? medEnheter, Guid? rettskildeId, HttpRequest request,
        RegelIdeDbContext db, VedtaksformTjeneste tjeneste, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            return Results.Ok(await tjeneste.KlassifiserAsync(skriv ?? false, rettskildeId, medRader ?? false, medEnheter: medEnheter ?? false, ct: ct));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("KlassifiserVedtaksform")
    .WithSummary("Issue #446 — leser Lovdatas rå HTML ledd for ledd og setter vedtaksformen (rent_endringsvedtak, rent_ikrafttredelsesvedtak, " +
        "rent_opphevingsvedtak, blandet, selvstendig, ukjent) med grunnlag, ikraftstatusen (ja, delvis, ikke_i_kraft, utlopt, ukjent; følger en " +
        "ikraftsetting i korpus) og rollen per ledd på nodene. ?skriv=true lagrer; ?medRader=true tar med hver kilde, ?medEnheter=true også rollen per lest enhet.");

// [Ny, issue #397] Konverter den lagrede kilde-HTML-en til én rettskilde på nytt med dagens parser (ny versjon hvis AKN endres).
app.MapPost("/api/rettskilder/{id:guid}/konverter-paa-nytt", async (Guid id, bool? skriv, HttpRequest request, RegelIdeDbContext db,
        RettskildeKonverterPaaNyttTjeneste tjeneste, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var rapport = await tjeneste.KjorAsync(id, skriv ?? false, bruker.Navn, ct);
        return rapport is null ? Results.NotFound(new { feil = "Fant ingen gjeldende primærkilde med lagret kilde-HTML." }) : Results.Ok(rapport);
    })
    .WithOpenApi()
    .WithName("KonverterRettskildePaaNytt")
    .WithSummary("Issue #397 — konverterer den lagrede kilde-HTML-en med dagens parser. Tørrkjøring viser eId-er som kommer til, " +
        "forsvinner eller får ny tekst; ?skriv=true importerer som en resynk (ny versjon når AKN endres) og klassifiserer den nye versjonen.");

app.MapPost("/api/lovdata/lovtidend-import", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, LovdataBulkHenter henter,
        LovtidendImportTjeneste tjeneste, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        return Results.Ok(await tjeneste.KjorAsync(henter.HentLovtidendDokumenterAsync(ct), skriv ?? false, ct));
    })
    .WithOpenApi()
    .WithName("ImporterLovtidendOrganiseringsvedtak")
    .WithSummary("Issue #395 del 2 — henter Norsk Lovtidend avd. I (2001–2025 og 2026) fra Lovdatas åpne API og importerer kunngjorte " +
        "organiseringsvedtak (tittelen gir en organiseringstype) som ikke finnes i korpuset (nøkkel: ELI = dokumenttype, dato og nummer), " +
        "gjennom samme parser og import som gjeldende-uttrekket. Ikrafttredelser holdes utenfor. ?skriv=true importerer; uten er det en " +
        "tørrkjøring med de samme tallene («importert» = ville blitt importert).");

app.MapPost("/api/departementer/livslop", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, DepartementLivslopTjeneste tjeneste,
        CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        return Results.Ok(await tjeneste.KjorAsync(skriv ?? false, bruker.Navn, ct));
    })
    .WithOpenApi()
    .WithName("DepartementenesLivslop")
    .WithSummary("Issue #395 del 3 (pilot) — departementenes livsløp fra organiseringsvedtakene: identiteter over tid (opprettelse, " +
        "navnebytter, nedleggelse), ressortfordelingen (hvilket departement som har forvaltningsansvaret for hvilken lov) og avvik mot " +
        "Lovdatas «Ansvarlig departement» (sekundær kontroll). ?skriv=true legger R oppretter, navneform «utgått» og F forvaltning inn som " +
        "forslag (maskinelt_foreslatt, forslagskøen); ingenting godkjennes.");

// [Ny, issue #394 AK 9] Departementenes navneformer får hjemmel i navnevedtaket, som forslag.
// [Ny, issue #390 AK 4] Registerkanter (kilde utenfor korpus av typen register) → kunnskapsstatus eksternt dokumentert, etter regel, med
// proveniens per kant. Bare kanter uten vurdert kunnskapsstatus. ?skriv=true skriver; uten er det en telling. /angre setter tilbake.
app.MapPost("/api/strukturkanter/registerkanter/eksternt-dokumentert", async (bool? skriv, HttpRequest request, RegelIdeDbContext db,
        RegisterkantKunnskapsstatusTjeneste tjeneste, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        return Results.Ok(await tjeneste.EtterfyllAsync(skriv ?? false, bruker.Navn, ct));
    })
    .WithOpenApi()
    .WithName("RegisterkanterEksterntDokumentert")
    .WithSummary("Issue #390 AK 4 — kanter med kilde utenfor korpus av typen register (Kartverket, Enhetsregisteret) og kunnskapsstatus ikke " +
        "vurdert får eksternt_dokumentert, med en proveniensrad per kant. Godkjenningen endres ikke. ?skriv=true skriver; uten er det en telling.");

app.MapPost("/api/strukturkanter/registerkanter/eksternt-dokumentert/angre", async (bool? skriv, HttpRequest request, RegelIdeDbContext db,
        RegisterkantKunnskapsstatusTjeneste tjeneste, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        return Results.Ok(await tjeneste.AngreAsync(skriv ?? false, bruker.Navn, ct));
    })
    .WithOpenApi()
    .WithName("RegisterkanterEksterntDokumentertAngre")
    .WithSummary("Issue #390 AK 4 — angrer etterfyllingen: registerkanter der siste kunnskapsstatus-endring var regelen, settes tilbake til " +
        "ikke vurdert, med en ny proveniensrad. ?skriv=true skriver; uten er det en telling.");

// [Ny, issue #419 avgjørelse 2] Forslag med hjemmel i merknader/veiledning i forskriftsteksten avvises maskinelt. ?skriv=true avviser;
// uten er det en tørrkjøring med de samme tallene. Godkjente og faglig vurderte kanter røres ikke.
app.MapPost("/api/strukturkanter/merknadshjemmel/avvis", async (bool? skriv, HttpRequest request, RegelIdeDbContext db,
        MerknadshjemmelAvvisningTjeneste tjeneste, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        return Results.Ok(await tjeneste.KjorAsync(skriv ?? false, ct));
    })
    .WithOpenApi()
    .WithName("AvvisMerknadshjemmel")
    .WithSummary("Issue #419 — forslag (maskinelt_foreslatt, manuelt_foreslatt) med hjemmel i en merknads- eller veiledningsnode avvises med " +
        "begrunnelsen «hjemmel er merknad/veiledning (#419)», skrevet som system-merknadsnoder. Godkjente og faglig vurderte kanter røres " +
        "ikke, men telles (ikkeBerort). ?skriv=true skriver; uten er det en tørrkjøring. Idempotent.");

// [Ny, issue #390 AK 2] Kortformen for hver kommune (kommunenavnet fra Kartverket) som navneform med grunn kortform, som FORSLAG.
app.MapPost("/api/omrader/kommuner/kortformer", async (bool? skriv, string? kommunenummer, HttpRequest request, RegelIdeDbContext db,
        KommuneKortformTjeneste tjeneste, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var numre = string.IsNullOrWhiteSpace(kommunenummer) ? null : kommunenummer.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return Results.Ok(await tjeneste.ForeslaAsync(skriv ?? false, bruker.Navn, numre, ct));
    })
    .WithOpenApi()
    .WithName("KommuneKortformer")
    .WithSummary("Issue #390 AK 2 — for hver kommune med territoriekant: kortformen (Kartverkets kommunenavn, «Alta») som navneform med grunn " +
        "kortform, registeret som kilde, eksternt_dokumentert og maskinelt_foreslatt. Kollisjoner (samme tekst som et annet område, en annen " +
        "aktør eller navneform) og kommuner med parallellnavn listes; referenten avgjøres av binding eller kontekst. Samiske og kvenske navn fra " +
        "Kartverkets gyldigeNavn foreslås som navneform med grunn parallellnavn (NyeParallellnavn). ?kommunenummer=5601,1515 avgrenser. ?skriv=true skriver.");

app.MapPost("/api/departementer/navneform-hjemmel", async (bool? skriv, HttpRequest request, RegelIdeDbContext db,
        DepartementNavneformHjemmelTjeneste tjeneste, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        return Results.Ok(await tjeneste.KjorAsync(skriv ?? false, bruker.Navn, ct));
    })
    .WithOpenApi()
    .WithName("DepartementNavneformHjemmel")
    .WithSummary("Issue #394 AK 9 — for hvert levende departement: navnevedtaket for gjeldende navn (fra livsløpet) mot hjemmelen navneformen " +
        "har i dag. ?skriv=true legger inn en ny navneform med hjemmel i navnevedtaket som forslag (maskinelt_foreslatt) som erstatter den " +
        "gamle; den gamle settes som erstattet først når forslaget godkjennes. Uten er det en tørrkjøring.");

app.MapPost("/api/aktorer/navneformforslag", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, AktoridentitetTjeneste identitet,
        CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        return Results.Ok(await identitet.ForeslaGjeldendeNavneformerAsync(skriv ?? false, bruker.Navn, ct));
    })
    .WithOpenApi()
    .WithName("ForeslaGjeldendeNavneformer")
    .WithSummary("Issue #385 AC1 — for hver aktør uten gjeldende navneform: registernavnet slås opp i lovteksten (hele ord, uten skille på " +
        "store/små bokstaver), og den ene egennavnformen loven bruker foreslås (tekstfunn når den er lik registernavnet, ellers normalisering). " +
        "?skriv=true lagrer forslagene (maskinelt_foreslatt); uten er det en tørrkjøring.");

// [Ny, oppdraget 2026-12-18 «tagg alt», docs/39] Taggingen av alle lag og eierskapsrettingen. Tørrkjøring er standard. Kjøres av hovedøkta etter
// fletting (kallrekkefølgen står i docs/39 §7).
app.MapPost("/api/tagging/alle-lag", async (bool? skriv, int? utvalgPerLag, int? fro, HttpRequest request, RegelIdeDbContext db,
        TaggingAlleLagTjeneste tjeneste, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        return Results.Ok(await tjeneste.KjorAsync(skriv ?? false, bruker.Navn, utvalgPerLag ?? 0, fro ?? 572, ct));
    })
    .WithOpenApi()
    .WithName("TaggAlleLag")
    .WithSummary("Docs/39 — tagger aktører med egennavn, generiske omtaler, klasser, roller, områder og begrepsforekomstene i gjeldende, primære " +
        "lover og forskrifter. Mønster mot registeret, ingen KI-kall. Kilde monster eller forekomst; eier er ansvarlig departement. ?skriv=true " +
        "lagrer; uten regnes bare planen (samme tall). ?utvalgPerLag=N gir et fast utvalg per lag til presisjonsmålingen (?fro=, standard 572).");

app.MapPost("/api/tagging/eierskap", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, TaggEierskapTjeneste tjeneste,
        CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        return Results.Ok(await tjeneste.RettAsync(skriv ?? false, bruker.Navn, ct));
    })
    .WithOpenApi()
    .WithName("RettTaggeierskap")
    .WithSummary("Docs/39 §3.2 — nasjonale tagger (aktørlaget, tagger mot navneform, klasse, rolle eller område) flyttes til rettskildens " +
        "ansvarlige departement. Virksomhetens eget arbeid listes, men endres ikke. ?skriv=true lagrer.");

app.MapPost("/api/aktorer/etterfyll-kilde-og-tagger", async (bool? skriv, HttpRequest request, RegelIdeDbContext db,
        AktoridentitetTjeneste identitet, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        return Results.Ok(await identitet.EtterfyllKildeOgTaggerAsync(skriv ?? false, bruker.Navn, ct));
    })
    .WithOpenApi()
    .WithName("EtterfyllKildeOgTagger")
    .WithSummary("Issue #385, Johanns presisering 2026-10-16 — for treff som alt finnes (strukturkanter med hjemmel-eId og en aktør i en " +
        "ende): navneformen får kilde der navnet står, spennet tagges der teksten er nøyaktig lik navneformen, og et treff via registernavnet " +
        "gir et navneformforslag. Med proveniens. ?skriv=true lagrer; uten rulles alt tilbake (tørrkjøring med de samme tallene).");

app.MapPost("/api/virksomhetsbegrep/{id:guid}/godkjenn", async (Guid id, HttpRequest request, RegelIdeDbContext db,
        AktoridentitetTjeneste identitet, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var b = await identitet.GodkjennNavneformAsync(id, bruker.Navn, ct);
            return b is null ? Results.NotFound(new { feil = $"Ingen navneform med id '{id}'." }) : Results.Ok(BegrepDto.FraEntitet(b));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("GodkjennNavneform")
    .WithSummary("Issue #385 — godkjenner et navneformforslag. En gjeldende navneform kan ikke godkjennes mens aktøren har en annen godkjent.");

app.MapPost("/api/virksomhetsbegrep/{id:guid}/avvis", async (Guid id, AvvisForslagRequest? body, HttpRequest request, RegelIdeDbContext db,
        AktoridentitetTjeneste identitet, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var r = await identitet.AvvisNavneformAsync(id, body?.Begrunnelse, bruker.Navn, ct);
            return r is null ? Results.NotFound(new { feil = $"Ingen navneform med id '{id}'." })
                : Results.Ok(new { navneform = BegrepDto.FraEntitet(r.Value.Navneform), antallTaggerSlettet = r.Value.TaggerSlettet });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("AvvisNavneform")
    .WithSummary("Issue #385 — avviser et navneformforslag. Raden arkiveres med hvem og hvorfor (slettes ikke); taggene som pekte på den, slettes. " +
        "[ENDRET #423] Også en navneform registrert før #385 (godkjenning NULL); en godkjent navneform avvises ikke.");

app.MapGet("/api/virksomheter/{id:guid}/aktortype-utsagn", async (Guid id, bool? visAvviste, AktoridentitetTjeneste identitet, CancellationToken ct) =>
        Results.Ok((await identitet.AktortypeUtsagnForAsync(id, visAvviste ?? false, ct)).Select(AktortypeUtsagnDto.FraEntitet)))
    .WithOpenApi()
    .WithName("HentAktortypeUtsagn")
    .WithSummary("Issue #385 AC4 — aktørtypen som modellutsagn: forslag og godkjente, med grunnlag (avviste med ?visAvviste=true).");

app.MapPost("/api/virksomheter/{id:guid}/aktortype-utsagn", async (Guid id, AktortypeUtsagnRequest body, HttpRequest request, RegelIdeDbContext db,
        AktoridentitetTjeneste identitet, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var u = await identitet.RegistrerAktortypeAsync(id, body.Aktortype, body.Ordningstype, body.Grunnlag.TilGrunnlag(), "aktorside",
                bruker.Navn, ct);
            return u is null ? Results.BadRequest(new { feil = "Utsagnet er avvist tidligere." }) : Results.Ok(AktortypeUtsagnDto.FraEntitet(u));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("RegistrerAktortypeUtsagn")
    .WithSummary("Issue #385 AC4 — registrerer aktørtypen med grunnlag og status. Godkjent setter aktørens aktørtype; et forslag endrer den ikke.");

app.MapPost("/api/aktortype-utsagn/{id:guid}/godkjenn", async (Guid id, HttpRequest request, RegelIdeDbContext db,
        AktoridentitetTjeneste identitet, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var u = await identitet.GodkjennAktortypeAsync(id, bruker.Navn, ct);
            return u is null ? Results.NotFound(new { feil = $"Intet aktørtype-utsagn med id '{id}'." }) : Results.Ok(AktortypeUtsagnDto.FraEntitet(u));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("GodkjennAktortypeUtsagn");

app.MapPost("/api/aktortype-utsagn/{id:guid}/avvis", async (Guid id, AvvisForslagRequest? body, HttpRequest request, RegelIdeDbContext db,
        AktoridentitetTjeneste identitet, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var u = await identitet.AvvisAktortypeAsync(id, body?.Begrunnelse, bruker.Navn, ct);
            return u is null ? Results.NotFound(new { feil = $"Intet aktørtype-utsagn med id '{id}'." }) : Results.Ok(AktortypeUtsagnDto.FraEntitet(u));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("AvvisAktortypeUtsagn");

var navneformBindinger = app.MapGroup("/api/navneform-bindinger").WithOpenApi();

app.MapGet("/api/navneformer/generiske", async (string? term, GeneriskNavneformTjeneste generiske, CancellationToken ct) =>
        Results.Ok(await generiske.OversiktAsync(term, ct)))
    .WithOpenApi()
    .WithName("HentGeneriskeNavneformer")
    .WithSummary("Issue #378 AC7 — «hvor brukes ‹styret›, og hva betyr det i hver rettskilde?»: hver generisk navneform (eller én, ?term=) " +
        "med rettskildene der den er tagget eller bundet, antall tagger og bindingene.");

app.MapPost("/api/navneformer/generiske", async (GeneriskNavneformRequest body, HttpRequest request, RegelIdeDbContext db,
        GeneriskNavneformTjeneste generiske, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var (navneform, varNy) = await generiske.OpprettEllerFinnAsync(body.Term, bruker.Navn, ct);
            return Results.Ok(new { navneform = BegrepDto.FraEntitet(navneform), varNy });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("OpprettGeneriskNavneform")
    .WithSummary("Issue #378 B4 — finner eller oppretter den generiske navneformen for termen (små bokstaver, én per term for hele korpuset).");

// [Ny, issue #394 AK 1] Standardreglene: navneform → hvordan referenten utledes, med grunnlag og kunnskapsstatus.
app.MapGet("/api/navneformer/generiske/standardregler", () => Results.Ok(GeneriskStandardregelTjeneste.Alle))
    .WithOpenApi()
    .WithName("HentGeneriskeStandardregler")
    .WithSummary("Issue #394 AK 1 — standardreglene for generiske navneformer («departementet» → ansvarlig departement etter " +
        "ressortfordelingen, Lovdata som sekundær kilde; «statsforvalteren» → klassen statsforvalter; «kommunen» → klassen kommune; " +
        "«fylkeskommunen» → klassen fylkeskommune, #470), med hjemlene (eId og ordlyd) for klasseregler.");

// [Ny, issue #394 AK 1/3/5] Oppslaget med kilden og premissene: binding (godkjent eller faglig vurdert) foran regel. ?bareRegel=true gir
// regelen alene (kaldsjekken: gir regelen samme svar som Johanns binding?).
app.MapGet("/api/navneformer/generiske/oppslag", async (Guid rettskildeId, Guid? navneformId, string? term, string? eid, DateOnly? dato,
        bool? bareRegel, Guid? taggId, GeneriskNavneformTjeneste generiske, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var nf = navneformId is { } nid ? await db.Begreper.FirstOrDefaultAsync(b => b.Id == nid, ct)
            : term is not null ? await generiske.FinnAsync(term, ct) : null;
        if (nf is null || nf.Navneformgrunn != VirksomhetsbegrepTjeneste.Generisk)
        {
            return Results.NotFound(new { feil = "Fant ingen generisk navneform (oppgi navneformId eller term)." });
        }
        try
        {
            // [ENDRET, issue #486] ?taggId= slår opp én forekomst: en vurdert tagg per forekomst går foran nodens binding.
            var o = await generiske.LosOppAsync(nf.Id, rettskildeId, eid, ct, dato, brukBindinger: bareRegel != true, taggId: taggId);
            var binding = o.Binding is null ? null : (await generiske.HentBindingerAsync(ider: [o.Binding.Id], visAvviste: true, ct: ct)).FirstOrDefault();
            KantnodeVisning? referent = o.Status == GeneriskOppslagstatus.Regel ? o.Regel?.ReferentVisning
                : o.Status == GeneriskOppslagstatus.Bundet ? binding?.Referent : null;
            return Results.Ok(new { navneformId = nf.Id, term = nf.Term, o.Status, o.Kilde, referent, binding, o.AntallForeslatteBindinger, regel = o.Regel,
                lesning = o.Lesning, forekomst = o.Forekomst });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("SlaOppGeneriskOmtale")
    .WithSummary("Issue #394 AK 1/3 — hva en generisk navneform betyr i en rettskilde (og valgfritt en node): status bundet | regel | " +
        "ubundet | flertydig | spenn_endret, kilde (binding/regel), bindingen som vant og standardregelens svar med premisser. " +
        "?bareRegel=true ser bort fra bindingene.");

// [Ny, issue #394] Målingen: hvor stor andel av rettskildene der ordet står, regelen løser — via ressortfordeling, via Lovdata, eller ikke.
app.MapGet("/api/navneformer/generiske/standardregel-dekning", async (string term, int? eksempler, GeneriskStandardregelTjeneste regler,
        CancellationToken ct) =>
    {
        try { return Results.Ok(await regler.DekningAsync(term, eksempler ?? 15, ct)); }
        catch (ArgumentException ex) { return Results.BadRequest(new { feil = ex.Message }); }
    })
    .WithOpenApi()
    .WithName("StandardregelDekning")
    .WithSummary("Issue #394 — for hver gjeldende primærrettskilde der termen står som eget ord: hva standardregelen gir (ressortfordeling, " +
        "Lovdata som sekundær kilde, fast referent, ikke løst, flertydig), med eksempler. Regelen alene, uten bindinger.");

// [Ny, issue #470] Den generiske navneformen «fylkeskommunen» som forslag, og bindingsforslag der én paragraf navngir én fylkeskommune.
// Tørrkjøring er standard (samme arbeid i en transaksjon som rulles tilbake). Idempotent. Kjøres av hovedøkta etter fletting. Tjenesten lages
// her, ikke i DI-oppsettet, så oppstarten er urørt (CLAUDE.md §4).
app.MapPost("/api/navneformer/generiske/fylkeskommunen", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            return Results.Ok(await new FylkeskommunenOppsettTjeneste(db).KjorAsync(skriv ?? false, bruker.Navn, ct));
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("GeneriskFylkeskommunen")
    .WithSummary("Issue #470 — den generiske navneformen «fylkeskommunen» (standardregelen «Klassen fylkeskommune», kl. § 2-1 første ledd og " +
        "§ 3-1) som forslag, bindingsforslag der én paragraf navngir nøyaktig én fylkeskommune, og listen over kilder som må bindes manuelt. " +
        "?skriv=true skriver; uten er det en tørrkjøring.");

// [Ny, prosjekteierens avgjørelse 2026-12-10, docs/37 §10.6] «statsforvaltaren», «statsforvalterens», «statsforvaltarens» (klassen statsforvalter)
// og «fylkesmannens» (den historiske klassen fylkesmann, som skrives hvis den mangler) som generiske navneformer, som forslag. Tørrkjøring er
// standard; idempotent. Tjenesten lages her, ikke i DI-oppsettet, så oppstarten er urørt (CLAUDE.md §4).
app.MapPost("/api/navneformer/generiske/statsforvalter-former", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            return Results.Ok(await new StatsforvalterNavneformerOppsettTjeneste(db).KjorAsync(skriv ?? false, bruker.Navn, ct));
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("GeneriskeStatsforvalterformer")
    .WithSummary("Prosjekteierens avgjørelse 2026-12-10 — de generiske navneformene «statsforvaltaren», «statsforvalterens» og «statsforvaltarens» " +
        "(standardregelen «Klassen statsforvalter») og «fylkesmannens» (den historiske klassen fylkesmann, gyldig til og med 2020, kgl.res. " +
        "18. desember 2020 nr. 2867 punkt 1 og 4) som forslag. Skriver den historiske klassen hvis den mangler. ?skriv=true skriver; uten er det " +
        "en tørrkjøring.");

// [Ny, prosjekteierens avgjørelse 2026-12-11, docs/37 §11.13] «politidistrikt» med bøyningsformene som generiske navneformer for klassen fra gruppen
// «Politi- og lensmannsdistrikter» i Forvaltningsdatabasen, som forslag. Kjøres etter fdb-grupper. Tørrkjøring er standard; idempotent.
app.MapPost("/api/navneformer/generiske/politidistrikt-former", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            return Results.Ok(await new PolitidistriktNavneformerOppsettTjeneste(db).KjorAsync(skriv ?? false, bruker.Navn, ct));
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("GeneriskePolitidistriktformer")
    .WithSummary("Prosjekteierens avgjørelse 2026-12-11 — «politidistrikt» med bøyningsformene (standardregelen «Klassen politidistrikt», " +
        "politiloven § 16 første ledd) som generiske navneformer for klassen «Politi- og lensmannsdistrikter» fra Forvaltningsdatabasen, som forslag. " +
        "Navngitte distrikter sperrer regelen. ?skriv=true skriver; uten er det en tørrkjøring.");

// [Ny, prosjekteierens avgjørelse 2026-12-18, docs/37 §14] «departementet» bundet til det bestemte departementet i hver lov og forskrift der ordet
// står (standardregelen «Ansvarlig departement»), og funn der det ikke kan avgjøres. Tørrkjøring er standard; idempotent. Tjenesten lages her, ikke i
// DI-oppsettet, så oppstarten er urørt (CLAUDE.md §4).
app.MapPost("/api/navneformer/generiske/departementet-bindinger", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            return Results.Ok(await new DepartementetBindingTjeneste(db, new StrukturkantTjeneste(db)).KjorAsync(skriv ?? false, bruker.Navn, ct));
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("DepartementetBindinger")
    .WithSummary("Prosjekteierens avgjørelse 2026-12-18 — binder den generiske navneformen «departementet» i hver gjeldende lov og forskrift der ordet " +
        "står, til departementet standardregelen «Ansvarlig departement» gir (ressortvedtak, ellers Lovdatas felt), som maskinelt forslag. Der det " +
        "ikke kan avgjøres entydig (flere departementer, nedlagt departement, kilden definerer ordet, delt ansvar, kildene spriker), blir kilden et " +
        "funn. Lovspesifikke roller «departementet» får I innehar fra departementet. ?skriv=true skriver; uten er det en tørrkjøring.");

// [Ny, prosjekteierens avgjørelse 2026-12-18, docs/37 §14] Domstolene som klasser: «Tingretter» (gruppen i Forvaltningsdatabasen, medlemmene fra
// forskriften om rettskretser), kontroll av «Lagmannsrettene» (#560), «alminnelige domstoler» (domstolloven § 1) og de generiske navneformene for
// «tingretten», «lagmannsretten» og «retten». Tørrkjøring er standard; idempotent.
app.MapPost("/api/klasser/domstoler", async (bool? skriv, HttpRequest request, RegelIdeDbContext db, ForvaltningsdatabaseKlient fdb,
        CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            return Results.Ok(await new DomstolKlasserTjeneste(db, fdb, new StrukturkantTjeneste(db)).KjorAsync(skriv ?? false, bruker.Navn, ct));
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { feil = ex.Message });
        }
        catch (FdbUtilgjengeligException ex)
        {
            return Results.Problem(ex.Message, statusCode: 502);
        }
    })
    .WithOpenApi()
    .WithName("Domstolklasser")
    .WithSummary("Prosjekteierens avgjørelse 2026-12-18 — klassen «Tingretter» (gruppen 13611 i Forvaltningsdatabasen) med tingrettene forskriften om " +
        "rettskretser navngir som medlemmer (M med hjemmel, R administrativt_underordnet Domstoladministrasjonen med merknad), kontroll av " +
        "«Lagmannsrettene», klassen «alminnelige domstoler» (domstolloven § 1 første ledd) og de generiske navneformene «tingrett…», «lagmannsrett…» " +
        "og «retten», «rettens» med standardregler. ?skriv=true skriver; uten er det en tørrkjøring.");

navneformBindinger.MapGet("/", async (Guid? navneformId, Guid? rettskildeId, bool? visAvviste, bool? hjemmelEndret, GeneriskNavneformTjeneste generiske,
        CancellationToken ct) => Results.Ok(await generiske.HentBindingerAsync(navneformId, rettskildeId, visAvviste ?? false, ct,
            bareHjemmelEndret: hjemmelEndret ?? false)))
    .WithName("HentNavneformBindinger")
    .WithSummary("Issue #378 B5 — bindinger av generiske navneformer, valgfritt for én navneform og/eller én rettskilde. Avviste bare med ?visAvviste=true.");

// [Ny, issue #384] Bindinger som ikke kan flyttes entydig til den gjeldende versjonen av verket (paragrafspennet dekker andre noder der).
navneformBindinger.MapGet("/ikke-flyttbare", async (GeneriskNavneformTjeneste generiske, CancellationToken ct) =>
        Results.Ok(await generiske.IkkeFlyttbareAsync(ct)))
    .WithName("HentIkkeFlyttbareNavneformBindinger")
    .WithSummary("Issue #384 — bindingene registrert mot en eldre versjon av en rettskilde som ikke kan flyttes entydig til den gjeldende " +
        "(et endepunkt i paragrafspennet er borte, eller spennet dekker andre noder). De brukes ikke i den nye versjonen; registrer dem på nytt.");

navneformBindinger.MapPost("/", async (NavneformBindingRequest body, HttpRequest request, RegelIdeDbContext db,
        GeneriskNavneformTjeneste generiske, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        if (body.NavneformId is not { } nid || body.RettskildeId is not { } rid)
        {
            return Results.BadRequest(new { feil = "navneformId og rettskildeId er påkrevd." });
        }
        try
        {
            return Results.Ok(await generiske.OpprettBindingAsync(body.TilNy(nid, rid), bruker.Navn, ct));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OpprettNavneformBinding")
    .WithSummary("Issue #378 B5 — binder en generisk navneform i én rettskilde (valgfritt paragrafspenn) til en virksomhet eller et klasse-/" +
        "rollebegrep, med hjemmel eller kilde utenfor korpus, kunnskapsstatus og godkjenning (standard manuelt_foreslatt).");

navneformBindinger.MapPost("/{id:guid}/godkjenn", async (Guid id, HttpRequest request, RegelIdeDbContext db,
        GeneriskNavneformTjeneste generiske, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var b = await generiske.GodkjennAsync(id, bruker.Navn, ct);
            return b is null ? Results.NotFound(new { feil = $"Ingen binding med id '{id}'." }) : Results.Ok(b);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("GodkjennNavneformBinding");

navneformBindinger.MapPost("/{id:guid}/avvis", async (Guid id, AvvisNavneformBindingRequest? body, HttpRequest request, RegelIdeDbContext db,
        GeneriskNavneformTjeneste generiske, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var b = await generiske.AvvisAsync(id, bruker.Navn, body?.Begrunnelse, ct);
            return b is null ? Results.NotFound(new { feil = $"Ingen binding med id '{id}'." }) : Results.Ok(b);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("AvvisNavneformBinding")
    .WithSummary("Issue #378 — avviser en binding (også en godkjent). Raden slettes ikke; hvem, når og begrunnelse lagres.");

var navnekandidater = app.MapGroup("/api/navnekandidater").WithOpenApi();

// [Ny, docs/31-navneform-berikelse-snl-ssr-spesifikasjon.md §5 punkt 5] Berikelse (SNL-alias/URL/orgnr,
// SSR-bekreftelse) er IKKE lagret på selve NavnekandidatEntitet-raden (se
// NavnekandidatEntitet.OppdagelsesKilde sin kommentar — kun cache-tabellen er ny). Slås derfor opp HER,
// på LESETIDSPUNKTET, fra EksternNavneoppslagCacheEntitet ved ForeslattTekst (normalisert) som term —
// én batch-spørring for hele lista (unngår N+1 mot cache-tabellen).
// <para>
// [Rettet, issue #117] Gatingen her var TIDLIGERE på OppdagelsesKilde (kun det nye "stor bokstav"-
// mønsteret) — nå på Kategori == "virksomhet". Grunn: ALLE "virksomhet"-kandidater (uansett hvilket av
// de to gjenværende mønstrene — flerords-institusjonsord ELLER det brede stor-bokstav-mønsteret — som
// oppdaget dem, se NavnekandidatOppdagelseTjeneste.SveipAsync sin klassekommentar) klassifiseres nå
// gjennom SAMME SNL/SSR-klassifiseringskjede og skriver dermed til NØYAKTIG samme cache-tabell. En
// "virksomhet"-rad kan derfor ha en reell cache-treff å vise, uavhengig av HVILKET mønster som
// oppdaget den. OppdagelsesKilde forblir uendret som diskriminator for UI-visning av selve
// oppdagelsesKILDEN — kun selve berikelse-OPPSLAGET er nå bredere. "gruppe"-kandidater slås aldri opp
// (de sendes aldri til SNL/SSR i utgangspunktet, se SveipAsync sin "scopet til virksomhet"-begrunnelse).
// </para>
static async Task<List<NavnekandidatDto>> BerikNavnekandidaterAsync(
    IReadOnlyList<NavnekandidatEntitet> kandidater, RegelIdeDbContext db, CancellationToken ct)
{
    // [ENDRET, issue #203 pkt. 2/3] "administrativ_inndeling" lagt til ved siden av "virksomhet" —
    // begge kategoriene går gjennom NØYAKTIG samme SNL/SSR-klassifiseringskjede (KlassifiserAsync), en
    // "administrativ_inndeling"-rad har derfor akkurat samme cache-treff å vise (typisk SSR-bekreftelse
    // med SsrObjektType «Nasjon»/«Fylke»/«Kommune» — selve grunnen den ble klassifisert dit i
    // utgangspunktet). "gruppe" sendes fortsatt ALDRI til SNL/SSR, se SveipAsync.
    // [ENDRET, issue #310] "administrativ_inndeling" → "omrade" (kategorien er slått inn der).
    var termer = kandidater
        .Where(k => k.Kategori is "virksomhet" or Nodetyper.Omrade)
        .Select(k => k.ForeslattTekst.ToLowerInvariant())
        .Distinct()
        .ToList();
    if (termer.Count == 0) return kandidater.Select(NavnekandidatDto.FraEntitet).ToList();

    var cacheRader = await db.EksternNavneoppslagCache.Where(c => termer.Contains(c.Term)).ToListAsync(ct);
    var snlPerTerm = cacheRader.Where(c => c.Kilde == "snl").ToDictionary(c => c.Term);
    var ssrPerTerm = cacheRader.Where(c => c.Kilde == "ssr").ToDictionary(c => c.Term);

    return kandidater.Select(k =>
    {
        var dto = NavnekandidatDto.FraEntitet(k);
        if (k.Kategori is not ("virksomhet" or Nodetyper.Omrade)) return dto;

        snlPerTerm.TryGetValue(k.ForeslattTekst.ToLowerInvariant(), out var snl);
        ssrPerTerm.TryGetValue(k.ForeslattTekst.ToLowerInvariant(), out var ssr);
        var snlTreff = snl is { Treff: true };
        var alias = snlTreff && snl!.AliasJson is not null
            ? JsonSerializer.Deserialize<List<string>>(snl.AliasJson)
            : null;
        return dto with
        {
            SnlUrl = snlTreff ? snl!.EksternUrl : null,
            SnlAlias = alias,
            SnlOrganisasjonsnummer = snlTreff ? snl!.OrganisasjonsnummerFunnet : null,
            SsrBekreftetStedsnavn = ssr?.Treff,
            SsrObjektType = ssr is { Treff: true } ? ssr.TaksonomiKategori : null,
        };
    }).ToList();
}

navnekandidater.MapGet("/", async (string? status, string? kategori, Guid? rettskildeId, bool? behandletAutomatisk,
        string? konfidens, string? oppdagelsesKilde, NavnekandidatOppdagelseTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        // Samme eksplisitte "utelatt = kun Venter, 'Alle' = ingen filter"-mønster som
        // /api/virksomhet-kandidater — se den endepunktkommentaren.
        var effektivStatus = string.IsNullOrEmpty(status) ? "Venter" : status;
        var statusFilter = effektivStatus == "Alle" ? null : effektivStatus;
        var kandidater = await register.ListerAsync(
            statusFilter, kategori, rettskildeId, behandletAutomatisk,
            string.IsNullOrEmpty(konfidens) || konfidens == "Alle" ? null : konfidens, ct,
            string.IsNullOrEmpty(oppdagelsesKilde) ? null : oppdagelsesKilde);
        return Results.Ok(await BerikNavnekandidaterAsync(kandidater, db, ct));
    })
    .WithName("HentNavnekandidater")
    .WithSummary("Kandidatliste, valgfritt filtrert på status/kategori/rettskilde/behandletAutomatisk/konfidens/oppdagelsesKilde. status utelatt = kun 'Venter'; status='Alle' = ingen statusfilter. " +
        "konfidens: 'hoy'/'lav', eller 'ingen' for rader som ikke er SNL/SSR-klassifisert (alle 'gruppe'-kandidater). " +
        "oppdagelsesKilde='ki-fri-sveip' (issue #285) viser KUN KI-oppdagede kandidater, adskilt fra det deterministiske sveipet. " +
        "behandletAutomatisk (kun meningsfullt sammen med status='Avvist'): true = KUN rader ingen har rørt (BehandletAv tom), false = KUN manuelt avviste rader (BehandletAv satt). " +
        "Merk at automatisk avvisning IKKE lenger finnes (konfidens-runden 2026-09-09) — behandletAutomatisk=true beskriver derfor historiske rader. " +
        "'virksomhet'-kandidater (uansett oppdagelsesmønster, se issue #117) beriket med SNL-alias/URL/orgnr og SSR-bekreftelse når SNL/SSR-cachen har et treff for teksten.");

navnekandidater.MapPost("/sveip", async (HttpRequest request, SveipNavnekandidaterRequest body, bool? inkluderIkrafttredelseOgEndring,
        NavnekandidatOppdagelseTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var resultat = await register.SveipAsync(body.RettskildeId, bruker.Navn, ct, inkluderIkrafttredelseOgEndring ?? false);
            return Results.Ok(new SveipNavnekandidaterResultatDto(resultat.AntallTreffFunnet, resultat.AntallNyeKandidater, resultat.UtenforAktorkoen));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("SveipNavnekandidater")
    .WithSummary("docs/13-backlog.md §9 — regex-mønstergjenkjenning gjennom allerede importerte rettskilde-noder " +
        "(RettskildeId=null: hele korpuset, satt: kun én rettskilde). Idempotent (kjør flere ganger uten duplikater). " +
        "[Restrukturert, 2026-09-03] Dette er nå det ENESTE sveipendepunktet — dekker faste gruppe-/rollesubstantiv, " +
        "flerords-institusjonsord OG det brede 'stor bokstav midt i setning'-mønsteret (tidligere et eget " +
        "/sveip-storbokstav-endepunkt, docs/31 §6, nå fjernet — se NavnekandidatOppdagelseTjeneste.SveipAsync " +
        "sin klassekommentar). Klassifiseres mot LEVENDE eksterne SNL/SSR-API-er (per unikt navn i sveipet, cachet " +
        "på tvers av sveip) — SSR-bekreftet 'Nasjon'/'Fylke'/'Kommune' gir 'omrade' (før #310: 'administrativ_inndeling') i stedet for " +
        "'virksomhet' (issue #203 pkt. 3). Slår opp lærte korreksjonsregler (issue #203 pkt. 4) FØR materialisering.");

// [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283 AC1-4] Manuell inngangsdør fra
// TagTekst/RettskildeDetalj («Behandle som organ/gruppe →», tag-linjen for kind='begrep') — den ENESTE
// veien inn i navnekandidat-veiviseren utenom sveipet. GET-or-create på nøyaktig samme unike nøkkel som
// sveipet (RettskildeId, NodeEid, StartOffset), se OpprettEllerFinnAsync: en allerede eksisterende rad
// på samme posisjon gjenbrukes uendret i stedet for en duplikat. Kategori settes alltid til
// 'virksomhet' (bare et forhåndsvalg — steg 2 i veiviseren lar saksbehandleren endre det, ingen
// forgrening skjer FØR det steget). OppdagelsesKilde='manuell', Konfidens/KonfidensGrunn=null (aldri
// SNL/SSR-klassifisert). Bevisst INGEN ny TagKindId — sluttresultatet er uansett kind='begrep' pekende
// på navneform-Begrep-raden (docs/20 §2.6, det reverterte anti-mønsteret AC4 nevner).
navnekandidater.MapPost("/manuell", async (HttpRequest request, NavnekandidatManuellRequest body,
        NavnekandidatOppdagelseTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var kandidat = await register.OpprettEllerFinnAsync(
                body.ForeslattTekst.Trim(), "virksomhet", body.RettskildeId, body.NodeEid,
                body.StartOffset, body.EndOffset, bruker.Navn, ct,
                oppdagelsesKilde: NavnekandidatOppdagelseTjeneste.ManuellOppdagelsesKilde);
            return Results.Ok(NavnekandidatDto.FraEntitet(kandidat));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OpprettManuellNavnekandidat")
    .WithSummary("Issue #283 AC1-4 — manuell inngangsdør ('Behandle som organ/gruppe →' i TagTekst). " +
        "GET-or-create på (RettskildeId, NodeEid, StartOffset), samme idempotens som sveipet. " +
        "OppdagelsesKilde='manuell', Konfidens=null. Naviger til /navnekandidater/{id}/behandle etter opprettelse.");

navnekandidater.MapPost("/{id:guid}/godkjenn", async (Guid id, string? nodetype, HttpRequest request,
        NavnekandidatOppdagelseTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            // [ENDRET, issue #310] ?nodetype=klasse|rolle|omrade — påkrevd for en 'gruppe'-kandidat (uavklart).
            var oppdatert = await register.GodkjennAsync(id, bruker.Navn, ct, nodetype);
            return oppdatert is null ? Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." }) : Results.Ok(NavnekandidatDto.FraEntitet(oppdatert));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("GodkjennNavnekandidat")
    .WithSummary("klasse/rolle/omrade: oppretter et ekte begrep av den typen direkte. 'gruppe' (uavklart nodetype) krever " +
        "?nodetype=klasse|rolle|omrade (issue #310 — typen gjettes ikke). " +
        "'virksomhet': setter kun status — selve virksomhetskoblingen skjer manuelt via VirksomhetDetalj.");

navnekandidater.MapPost("/{id:guid}/avvis", async (Guid id, HttpRequest request, AvvisNavnekandidatRequest? body,
        NavnekandidatOppdagelseTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            // [ENDRET, issue #385 AC7] Valgfri begrunnelse («ikke en aktør, fordi …»). Raden slettes ikke.
            var oppdatert = await register.AvvisAsync(id, bruker.Navn, ct, body?.Begrunnelse);
            return oppdatert is null ? Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." }) : Results.Ok(NavnekandidatDto.FraEntitet(oppdatert));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("AvvisNavnekandidat");

// [Ny, navnekandidat-wizard-runden, 2026-09-07] ÉN kandidatrad — wizarden er en dypt lenkbar egen
// side og skal ikke hente hele køen for å finne én rad. Beriket på samme måte som listen (SNL/SSR),
// slik at wizardens kontekst-steg viser nøyaktig det samme som listeraden gjorde.
navnekandidater.MapGet("/{id:guid}", async (Guid id, NavnekandidatOppdagelseTjeneste register,
        RegelIdeDbContext db, CancellationToken ct) =>
    {
        var kandidat = await register.FinnAsync(id, ct);
        if (kandidat is null) return Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." });
        var beriket = await BerikNavnekandidaterAsync([kandidat], db, ct);
        return Results.Ok(beriket[0]);
    })
    .WithName("HentNavnekandidat")
    .WithSummary("Én kandidatrad, uansett status — beriket med SNL/SSR som listen.");

// [Ny, navnekandidat-wizard-runden, 2026-09-07, issue #203 pkt. 1] Retting av en kandidatrads TEKST
// (og eventuelt kategori) — steg 1 i wizarden. Eneste skrivende navnekandidat-endepunkt som virker
// UANSETT status, og den eneste veien tilbake fra "Avvist" til "Venter". Se
// NavnekandidatOppdagelseTjeneste.OppdaterAsync for hvorfor dette KUN er for regex-artefakter
// («Ø Suldal kommune»), ikke for legitime navn som skal forklares med en navneformgrunn i stedet.
navnekandidater.MapPatch("/{id:guid}", async (Guid id, HttpRequest request, OppdaterNavnekandidatRequest body,
        NavnekandidatOppdagelseTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var oppdatert = await register.OppdaterAsync(id, body.ForeslattTekst, body.Kategori, bruker.Navn, ct);
            return oppdatert is null
                ? Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." })
                : Results.Ok(NavnekandidatDto.FraEntitet(oppdatert));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OppdaterNavnekandidat")
    .WithSummary("Retter foreslått tekst/kategori. Virker uansett status; en 'Avvist' rad settes tilbake til 'Venter'.");

// [Ny, navnekandidat-wizard-runden, 2026-09-07] LUKKER KJEDEN for en 'virksomhet'-kandidat: navneform
// (med navneformgrunn) + status Godkjent + en TekstTagg som FAKTISK peker på virksomheten. Erstatter
// den tidligere blindveien der 'virksomhet'-godkjenning etterlot en tagg med RefId=null for alltid.
navnekandidater.MapPost("/{id:guid}/kobl-til-virksomhet", async (Guid id, HttpRequest request,
        KoblNavnekandidatTilVirksomhetRequest body, NavnekandidatOppdagelseTjeneste register,
        RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var resultat = await register.KoblTilVirksomhetAsync(
                id, body.VirksomhetId, body.Navneformgrunn, bruker.Navn, ct, body.Veiviser());
            return resultat is null
                ? Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." })
                : Results.Ok(NavnekandidatKoblingResultatDto.FraResultat(resultat));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KoblNavnekandidatTilVirksomhet")
    .WithSummary("Oppretter/gjenbruker navneformen med navneformgrunn, godkjenner raden, og kobler tekst-taggen til virksomheten.");

// [Ny, issue #394 AK 4] Veiviserens én-skjerm for generisk omtale: forslagene (mest sannsynlige øverst) med ferdig utfylt grunnlag.
navnekandidater.MapGet("/{id:guid}/generisk-kontekst", async (Guid id, GeneriskForslagTjeneste forslag, CancellationToken ct) =>
        await forslag.ForKandidatAsync(id, ct) is { } k ? Results.Ok(k) : Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." }))
    .WithName("HentGeneriskKandidatkontekst")
    .WithSummary("Issue #394 AK 4 — for en kandidat som er en generisk omtale: standardregelen og svaret den gir, forslag til referent " +
        "(standardregel, nevnt i samme rettskilde, navneformer som inneholder ordet, tidligere bindinger, ansvarlig departement) med grunn " +
        "og forhåndsutfylt grunnlag, antall forekomster i rettskilden og bindingene som alt finnes der. Skriver ingenting.");

// [Ny, issue #378 A2] «Marker som generisk» — valgfritt med binding for kandidatens rettskilde («bind generisk navneform for denne
// rettskilden»). Se NavnekandidatOppdagelseTjeneste.MarkerSomGeneriskAsync.
navnekandidater.MapPost("/{id:guid}/marker-generisk", async (Guid id, HttpRequest request, MarkerGeneriskRequest? body,
        NavnekandidatOppdagelseTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var resultat = await register.MarkerSomGeneriskAsync(id, body?.Binding?.TilNy(Guid.Empty, Guid.Empty), bruker.Navn, ct);
            return resultat is null
                ? Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." })
                : Results.Ok(new
                {
                    kandidat = NavnekandidatDto.FraEntitet(resultat.Kandidat),
                    navneform = BegrepDto.FraEntitet(resultat.Navneform),
                    resultat.VarNyNavneform,
                    binding = resultat.Binding,
                    resultat.TaggId,
                    resultat.NodeEid,
                });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("MarkerNavnekandidatSomGenerisk")
    .WithSummary("Issue #378 A2 — oppretter/gjenbruker den generiske navneformen for termen, kobler taggen til den og godkjenner kandidaten. " +
        "Med binding: binder navneformen for kandidatens rettskilde (referent, valgfritt paragrafspenn, hjemmel eller kilde utenfor korpus, " +
        "kunnskapsstatus, godkjenning).");

// [Ny, gruppemedlemskap-runden, 2026-09-08, issue #164] Wizardens nye vei: kandidaten peker på en
// virksomhet som er navngitt som MEDLEM av et eksisterende gruppebegrep. Gjør alt
// /kobl-til-virksomhet gjør, pluss en tildelingskant (M/I, før #311 myndighetstildeling) hjemlet i KANDIDATENS EGEN
// rettskilde — se NavnekandidatOppdagelseTjeneste.KoblTilGruppemedlemskapAsync.
navnekandidater.MapPost("/{id:guid}/kobl-til-gruppemedlemskap", async (Guid id, HttpRequest request,
        KoblNavnekandidatTilGruppemedlemskapRequest body, NavnekandidatOppdagelseTjeneste register,
        RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var resultat = await register.KoblTilGruppemedlemskapAsync(
                id, body.VirksomhetId, body.GruppeBegrepId, body.Navneformgrunn, bruker.Navn, ct, body.Veiviser());
            return resultat is null
                ? Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." })
                : Results.Ok(NavnekandidatGruppemedlemskapResultatDto.FraResultat(resultat));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KoblNavnekandidatTilGruppemedlemskap")
    .WithSummary("Som /kobl-til-virksomhet, pluss en myndighetstildeling som gjør virksomheten medlem av " +
        "gruppebegrepet — hjemlet i kandidatens EGEN rettskilde (det er der navnet står). Idempotent.");

// [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283 AC5/AC6] Generalisert
// Myndighetstildeling — det valgfrie «Rolle tildelt her»-steget i veiviseren, for BÅDE
// 'virksomhet'- og 'gruppemedlem'-slaget (til forskjell fra /kobl-til-gruppemedlemskap, som er bundet
// til gruppemedlem-sporets EGEN gruppe). Kan kombineres med /kobl-til-gruppemedlemskap på samme
// kandidat — begge kaller samme idempotente kjedelukking.
navnekandidater.MapPost("/{id:guid}/kobl-til-myndighetstildeling", async (Guid id, HttpRequest request,
        KoblNavnekandidatTilMyndighetstildelingRequest body, NavnekandidatOppdagelseTjeneste register,
        RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var resultat = await register.KoblTilMyndighetstildelingAsync(
                id, body.VirksomhetId, body.RolleBegrepId, body.HjemmelEid,
                body.Paragrafspenn?.Select(p => new ParagrafspennPar(p.FraEid, p.TilEid)).ToList(),
                body.Vilkaar, body.Navneformgrunn, bruker.Navn, ct, body.Veiviser());
            return resultat is null
                ? Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." })
                : Results.Ok(NavnekandidatMyndighetstildelingResultatDto.FraResultat(resultat));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KoblNavnekandidatTilMyndighetstildeling")
    .WithSummary("Issue #283 AC5/AC6 — speil av /kobl-til-gruppemedlemskap, men for et FRITT valgt " +
        "rollebegrep + eget paragrafspenn/vilkår, uten gruppekoblingen. Hjemlet i kandidatens egen " +
        "rettskilde. Idempotent.");

// [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283 AC7/AC8] «Relasjon til annen
// virksomhet» — løser issue #263 AC2/AC3 sitt «Minimalt»-nivå (forhåndsutfylt snarvei, ingen
// automatisk mønstergjenkjenning, se #263 AC1 som er eksplisitt utenfor).
navnekandidater.MapPost("/{id:guid}/kobl-til-relasjon", async (Guid id, HttpRequest request,
        KoblNavnekandidatTilRelasjonRequest body, NavnekandidatOppdagelseTjeneste register,
        RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var resultat = await register.KoblTilRelasjonAsync(
                id, body.VirksomhetId, body.Navneformgrunn, body.MotpartVirksomhetId, body.RelasjonsType,
                body.HjemletHer, body.Kommentar, bruker.Navn, ct, body.KildeUtenforKorpusType,
                body.KildeUtenforKorpusDokumentasjon, body.Veiviser());
            return resultat is null
                ? Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." })
                : Results.Ok(NavnekandidatRelasjonResultatDto.FraResultat(resultat));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KoblNavnekandidatTilRelasjon")
    .WithSummary("Issue #283 AC7/AC8, #263 AC2/AC3 'Minimalt'-nivå — kobler kandidatens virksomhet " +
        "(Fra-siden) til en fritt valgt motpart via en eksisterende relasjonstype. HjemletHer=true " +
        "hjemler relasjonen i kandidatens egen rettskilde/node, false lagrer kun en fritekst-kommentar. " +
        "Idempotent.");

// [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283 AC9] Gruppe-av-gruppe fra
// veiviserens gruppe-spor — oppretter gruppebegrepet OG en M-kant (før #311 gruppemedlemskap) i én atomisk
// handling (klienten kjenner ikke det nye gruppebegrepets id på forhånd).
navnekandidater.MapPost("/{id:guid}/kobl-til-gruppe-av-gruppe", async (Guid id, HttpRequest request,
        KoblNavnekandidatTilGruppeAvGruppeRequest body, NavnekandidatOppdagelseTjeneste register,
        RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var resultat = await register.KoblTilGruppeAvGruppeAsync(
                id, body.OverordnetGruppeBegrepId, bruker.Navn, ct, body.Nodetype);
            return resultat is null
                ? Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." })
                : Results.Ok(NavnekandidatGruppeAvGruppeResultatDto.FraResultat(resultat));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KoblNavnekandidatTilGruppeAvGruppe")
    .WithSummary("Issue #283 AC9 — som /godkjenn for 'gruppe'-kandidater, pluss en M-strukturkant " +
        "som gjør det NYE gruppebegrepet til medlem av OverordnetGruppeBegrepId, hjemlet i kandidatens " +
        "egen rettskilde. Kun for gruppe-/klasse-/rolle-/områdekandidater med Status='Venter'. " +
        "[ENDRET, issue #310] Nodetype påkrevd i body for en 'gruppe'-kandidat.");

// [Ny, issue #298 AC3] «Fast, nasjonalt begrep»-grenen av gruppe-sporet — alternativet til det vanlige
// /godkjenn for en 'gruppe'-kandidat når saksbehandleren eksplisitt avgjør at begrepet IKKE skal
// lovscopes (f.eks. «Kongen»). Get-or-create: gjenbruker et eksisterende fast begrep med samme Term
// (case-insensitiv) i stedet for å opprette en dublett — se
// VirksomhetsbegrepTjeneste.OpprettEllerGjenbrukFastGruppebegrepAsync.
navnekandidater.MapPost("/{id:guid}/godkjenn-som-fast-gruppebegrep", async (Guid id, string? nodetype, HttpRequest request,
        NavnekandidatOppdagelseTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var resultat = await register.KoblTilFastGruppebegrepAsync(id, bruker.Navn, ct, nodetype);
            return resultat is null
                ? Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." })
                : Results.Ok(NavnekandidatFastGruppebegrepResultatDto.FraResultat(resultat));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("GodkjennNavnekandidatSomFastGruppebegrep")
    .WithSummary("Issue #298 AC3 — alternativet til /godkjenn for 'gruppe'-kandidater: oppretter (eller " +
        "gjenbruker, hvis Term alt finnes som fast begrep) et gruppebegrep UTEN lovkilde (LovkildeId=null), " +
        "delt på tvers av alle lover. Kun for gruppe-/klasse-/rolle-/områdekandidater med Status='Venter'. " +
        "[ENDRET, issue #310] ?nodetype=klasse|rolle|omrade påkrevd for en 'gruppe'-kandidat.");

navnekandidater.MapPost("/godkjenn-batch", async (HttpRequest request, NavnekandidatBatchRequest body,
        NavnekandidatOppdagelseTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var rader = new List<NavnekandidatBatchRadDto>();
        foreach (var id in body.Ider)
        {
            try
            {
                var oppdatert = await register.GodkjennAsync(id, bruker.Navn, ct);
                rader.Add(oppdatert is null
                    ? new NavnekandidatBatchRadDto(id, false, $"Ingen kandidat med id '{id}'.", null)
                    : new NavnekandidatBatchRadDto(id, true, null, NavnekandidatDto.FraEntitet(oppdatert)));
            }
            catch (ArgumentException ex)
            {
                rader.Add(new NavnekandidatBatchRadDto(id, false, ex.Message, null));
            }
        }
        return Results.Ok(new NavnekandidatBatchResultatDto(rader));
    })
    .WithName("GodkjennNavnekandidaterBatch")
    .WithSummary("Massegodkjenning (store test-sveip-mengder) — server-side batch med per-rad-feilhåndtering, " +
        "samme mønster som /api/virksomhet-kandidater/godkjenn-batch. klasse/rolle/omrade oppretter et ekte begrep PER " +
        "rad som lykkes; 'gruppe' (uavklart nodetype) gir en feilrad — velg typen først (issue #310); " +
        "'virksomhet' setter kun status — se GodkjennNavnekandidat-endepunktet over.");

navnekandidater.MapPost("/avvis-batch", async (HttpRequest request, NavnekandidatBatchRequest body,
        NavnekandidatOppdagelseTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var rader = new List<NavnekandidatBatchRadDto>();
        foreach (var id in body.Ider)
        {
            try
            {
                var oppdatert = await register.AvvisAsync(id, bruker.Navn, ct);
                rader.Add(oppdatert is null
                    ? new NavnekandidatBatchRadDto(id, false, $"Ingen kandidat med id '{id}'.", null)
                    : new NavnekandidatBatchRadDto(id, true, null, NavnekandidatDto.FraEntitet(oppdatert)));
            }
            catch (ArgumentException ex)
            {
                rader.Add(new NavnekandidatBatchRadDto(id, false, ex.Message, null));
            }
        }
        return Results.Ok(new NavnekandidatBatchResultatDto(rader));
    })
    .WithName("AvvisNavnekandidaterBatch")
    .WithSummary("Masseavvisning — server-side batch med per-rad-feilhåndtering.");

// [Ny, issue #299 AC3/AC4] «Behandle gruppen» — den grupperte visningen i NavnekandidaterListe.tsx sin
// virksomhet-gren: SAMME valgte/opprettede virksomhet kobles til ALLE kandidatene i body.Ider i ett
// kall. Til forskjell fra godkjenn-/avvis-batch over (N UAVHENGIGE enkeltrad-kall) er poenget her
// nettopp at ALLE radene skal DELE samme utfall — men ingen delt-opprettelse-cache trengs (til
// forskjell fra /godkjenn-gruppe-batch under): KoblTilVirksomhetAsync sin navneform-gjenbruk er alt
// idempotent per (Term, VirksomhetId) via LukkKjedenMotVirksomhetAsync, så et rent løkke-over-id-er-kall
// mot den EKSISTERENDE, uendrede metoden er trygt og tilstrekkelig.
navnekandidater.MapPost("/kobl-til-virksomhet-batch", async (HttpRequest request,
        KoblNavnekandidaterTilVirksomhetBatchRequest body, NavnekandidatOppdagelseTjeneste register,
        RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var rader = new List<NavnekandidatBatchRadDto>();
        foreach (var id in body.Ider)
        {
            try
            {
                if (body.Omkategoriser) await register.OmkategoriserVentendeAsync(id, "virksomhet", bruker.Navn, ct);
                var resultat = await register.KoblTilVirksomhetAsync(id, body.VirksomhetId, body.Navneformgrunn, bruker.Navn, ct);
                rader.Add(resultat is null
                    ? new NavnekandidatBatchRadDto(id, false, $"Ingen kandidat med id '{id}'.", null)
                    : new NavnekandidatBatchRadDto(id, true, null, NavnekandidatDto.FraEntitet(resultat.Kandidat)));
            }
            catch (ArgumentException ex)
            {
                rader.Add(new NavnekandidatBatchRadDto(id, false, ex.Message, null));
            }
        }
        return Results.Ok(new NavnekandidatBatchResultatDto(rader));
    })
    .WithName("KoblNavnekandidaterTilVirksomhetBatch")
    .WithSummary("Issue #299 AC3/AC4 — «Behandle gruppen» for 'virksomhet'-kandidater: SAMME valgte/" +
        "opprettede virksomhet kobles til ALLE kandidatene i body.Ider (N KoblNavnekandidatTilVirksomhet-" +
        "kall, idempotent navneform-gjenbruk per (Term, VirksomhetId) gjør gjentatte kall trygt).");

// [Ny, issue #299 AC3/AC4] «Behandle gruppen» — gruppe-/administrativ_inndeling-grenen: ETT delt
// begrep (opprettet/gjenbrukt PER DISTINKT rettskilde når Fast=false, ÉN gang totalt når Fast=true)
// koblet til ALLE kandidatene i body.Ider, i stedet for N uavhengige /godkjenn-kall (som ville kastet
// for rad 2..N på nøyaktig samme Term+LovkildeId — se GodkjennGruppeBatchAsync sin metodekommentar).
navnekandidater.MapPost("/godkjenn-gruppe-batch", async (HttpRequest request, NavnekandidatGruppeBatchRequest body,
        NavnekandidatOppdagelseTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        IReadOnlyList<NavnekandidatGruppeBatchRad> rader;
        try
        {
            rader = await register.GodkjennGruppeBatchAsync(body.Ider, body.Fast, bruker.Navn, body.TilKategori, ct);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
        return Results.Ok(new NavnekandidatBatchResultatDto(
            rader.Select(r => new NavnekandidatBatchRadDto(
                r.Id, r.Ok, r.Feil, r.Resultat is null ? null : NavnekandidatDto.FraEntitet(r.Resultat))).ToList()));
    })
    .WithName("GodkjennNavnekandidaterGruppeBatch")
    .WithSummary("Issue #299 AC3/AC4 — «Behandle gruppen» for klasse/rolle/omrade (issue #310; TilKategori velger typen " +
        "for kandidater med uavklart 'gruppe'): ETT " +
        "delt begrep koblet til ALLE kandidatene i body.Ider, i stedet for N uavhengige /godkjenn-kall. " +
        "Se NavnekandidatOppdagelseTjeneste.GodkjennGruppeBatchAsync for cache-nøkkelen (per rettskilde, " +
        "eller totalt når body.Fast).");

// [Ny, «flytt Slett inn i massehandling-raden», 2026-09-02] Massesletting av et PRESIST avkrysset
// utvalg — komplementær til DELETE / under (filter-basert, se DEN endepunktkommentaren for hvorfor
// begge fortsatt finnes). Samme løkke-over-id-liste-mønster som /forslag/slett-batch
// (TjenesteregisterTjeneste.SlettForslagAsync), her over den allerede eksisterende SlettAsync — ingen
// egen batch-metode i tjenesten trengtes, samme "tynt endepunkt, tjenestemetoden gjør ett" -linje som
// resten av navnekandidat-endepunktene. Ingen GjeldendeBrukerTjeneste-sjekk, samme som enkeltrad-
// DELETE /{id:guid} under (SlettAsync har ingen "BehandletAv"-felt å fylle, til forskjell fra
// Godkjenn/Avvis).
navnekandidater.MapPost("/slett-batch", async (NavnekandidatBatchRequest body,
        NavnekandidatOppdagelseTjeneste register, CancellationToken ct) =>
    {
        var rader = new List<NavnekandidatSlettBatchRadDto>();
        foreach (var id in body.Ider)
        {
            var slettet = await register.SlettAsync(id, ct);
            rader.Add(slettet
                ? new NavnekandidatSlettBatchRadDto(id, true, null)
                : new NavnekandidatSlettBatchRadDto(id, false, $"Ingen kandidat med id '{id}'."));
        }
        return Results.Ok(new NavnekandidatSlettBatchResultatDto(rader));
    })
    .WithName("SlettNavnekandidaterBatch")
    .WithSummary("Massesletting av et PRESIST avkrysset utvalg (samme rad-utvalg som Godkjenn/Avvis " +
        "valgte) — ekte sletting, uansett status, samme som enkeltrad-DELETE. Til forskjell fra " +
        "DELETE / (filter-basert, treffer et helt filtrert delsett uavhengig av avkrysning).");

// [Ny, 2026-08-30] Sletting — ekte, ikke soft-delete (se NavnekandidatOppdagelseTjeneste.SlettAsync for
// hvorfor: ren oppdagelseskø, ingen Entitetsstatus/proveniens-kobling som ville tilsi mykslette).
// Trengs fordi OpprettEllerFinnAsync sin posisjonsbaserte idempotens ellers hindrer et nytt sveip i
// noensinne å re-evaluere allerede sveipet tekst mot nye/endrede mønsterregler uten ekte sletting her.

navnekandidater.MapDelete("/{id:guid}", async (Guid id, NavnekandidatOppdagelseTjeneste register, CancellationToken ct) =>
        await register.SlettAsync(id, ct)
            ? Results.NoContent()
            : Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." }))
    .WithName("SlettNavnekandidat")
    .WithSummary("Ekte sletting av ÉN rad, uansett status — til forskjell fra /api/virksomhet-kandidater sin " +
        "hardslett-KUN-'Avvist'-begrensning (docs/20 §2.6). Se NavnekandidatOppdagelseTjeneste.SlettAsync.");

navnekandidater.MapDelete("/", async (string? status, string? kategori, Guid? rettskildeId, bool? behandletAutomatisk,
        NavnekandidatOppdagelseTjeneste register, CancellationToken ct) =>
    {
        var antallSlettet = await register.SlettAlleAsync(status, kategori, rettskildeId, behandletAutomatisk, ct);
        return Results.Ok(new SlettNavnekandidaterResultatDto(antallSlettet));
    })
    .WithName("SlettAlleNavnekandidater")
    .WithSummary("Massesletting, samme valgfrie filterparametre som GET / (status/kategori/rettskildeId/behandletAutomatisk) — " +
        "MERK: her betyr utelatt status 'ingen statusfilter' (slett ALLE statuser), IKKE GET / sin " +
        "'utelatt = kun Venter'-standard — klienten sender alltid eksplisitt status. Ekte, irreversibel " +
        "sletting; klienten MÅ vise antall og be om bekreftelse FØR kallet.");

// ---------- Begrepsforekomster — begrepsoppdagelse M1/M11 (docs/24) ----------
// Arbeidskø for begreps-FOREKOMSTER funnet ved deterministisk sveip av allerede importert
// rettskildetekst — se BegrepsforekomstTjeneste/BegrepsoppdagelseSveipTjeneste for hele resonnementet.
// Samme formmessige mønster som /api/virksomhet-kandidater over, men uten en virksomhetId-parameter på
// sveipet selv (M1/M11 er virksomhetsagnostiske strukturmønstre, ikke en bekreftelse mot en kjent
// virksomhets navneformer) — virksomhetId oppgis først ved GODKJENNING (hvilket register begrepet skal
// landes i).

var begrepsforekomster = app.MapGroup("/api/begrepsforekomster").WithOpenApi();

begrepsforekomster.MapGet("/", async (Guid? rettskildeId, string? monsterId, string? status, string? konfidens,
        BegrepsforekomstTjeneste register, CancellationToken ct) =>
    {
        // Samme eksplisitte "utelatt = kun Venter, 'Alle' = ingen filter"-mønster som
        // /api/virksomhet-kandidater og /api/navnekandidater — se den endepunktkommentaren.
        var effektivStatus = string.IsNullOrEmpty(status) ? "Venter" : status;
        var statusFilter = effektivStatus == "Alle" ? null : effektivStatus;
        // [Ny, definisjonsmønster-runden, 2026-09-09, issue #214 akseptansekriterium 3] konfidens-filter,
        // samme "'Alle'/utelatt = ingen filter"-form som /api/navnekandidater sitt. Merk forskjellen fra
        // status: konfidens har INGEN standardverdi — utelates den, vises alle konfidensnivåer, siden lav
        // konfidens er en synlig, behandlingsbar tilstand og ikke en skjult tilstand (docs/31 §9).
        var konfidensFilter = string.IsNullOrEmpty(konfidens) || konfidens == "Alle" ? null : konfidens;
        return Results.Ok((await register.ListerAsync(rettskildeId, monsterId, statusFilter, konfidensFilter, ct))
            .Select(BegrepsforekomstDto.FraEntitet));
    })
    .WithName("HentBegrepsforekomster")
    .WithSummary("Kandidatliste, valgfritt filtrert på rettskilde/mønster-id/status/konfidens. status utelatt = kun 'Venter'; status='Alle' = ingen statusfilter. " +
        "konfidens: 'hoy'/'middels'/'lav'/'krever_oppslag', eller utelatt/'Alle' = ingen konfidensfilter. " +
        "Innenfor M11 skiller konfidensen markørklassene: 'hoy' = «Med X menes/forstås/regnes», 'lav' = «X beregnes/angir» (issue #214).");

begrepsforekomster.MapPost("/sveip", async (HttpRequest request, SveipBegrepsforekomsterRequest body, bool? inkluderIkrafttredelseOgEndring,
        BegrepsoppdagelseSveipTjeneste sveip, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var resultat = await sveip.SveipAsync(body.RettskildeId, bruker.Navn, ct, inkluderIkrafttredelseOgEndring ?? false);
            return Results.Ok(new SveipBegrepsforekomsterResultatDto(resultat.AntallTreffFunnet, resultat.AntallNyeForekomster));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("SveipBegrepsforekomster")
    .WithSummary("docs/24 §3 — M1 (eksplisitt definisjonsliste) og M11 (egen definisjonsparagraf) mot allerede " +
        "importerte rettskilde-noder (RettskildeId=null: hele det delte/nasjonale korpuset, satt: kun én " +
        "rettskilde). Idempotent (kjør flere ganger uten duplikater).");

// [Ny, begrepsregisteret 2026-12-24] Retter M1-begrepene, forekomstene og taggene som fikk en hale-parentes i termen («rettsgebyr (R)»).
// Tørrkjøring er standard; ?skriv=true lagrer. Idempotent: en ny kjøring gir 0. Ingen KI-kall og ingen nettverkskall.
begrepsforekomster.MapPost("/rett-haleparentes", async (bool? skriv, HttpRequest request, RegelIdeDbContext db,
        BegrepHaleparentesRettingTjeneste tjeneste, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        return Results.Ok(await tjeneste.RettAsync(skriv ?? false, bruker.Navn, ct));
    })
    .WithName("RettHaleparentesIM1Termer")
    .WithSummary("Begrepsregisteret 2026-12-24 — en forkortelse, kortform eller engelsk term i parentes rett før kolon i en definisjonsliste " +
        "(M1) ble med i termen («rettsgebyr (R)»). Retter termen på de maskinelt foreslåtte begrepene (id og tagger beholdes), forekomstene og " +
        "spennet på taggene, slår sammen en dublett hos samme eier i samme rettskilde og skriver proveniens. ?skriv=true lagrer.");

begrepsforekomster.MapPost("/{id:guid}/godkjenn", async (Guid id, HttpRequest request, GodkjennBegrepsforekomstRequest body,
        BegrepsforekomstTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var oppdatert = await register.GodkjennAsync(id, body.VirksomhetId, bruker.Navn, ct);
            return oppdatert is null ? Results.NotFound(new { feil = $"Ingen forekomst med id '{id}'." }) : Results.Ok(BegrepsforekomstDto.FraEntitet(oppdatert));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("GodkjennBegrepsforekomst")
    .WithSummary("Oppretter et nytt Begrep i angitt virksomhets register OG en ekte TekstTagg (kind='begrep', RefId=det nye begrepet) — revaliderer mot nodens DÅVÆRENDE tekst FØR noe opprettes.");

begrepsforekomster.MapPost("/{id:guid}/avvis", async (Guid id, HttpRequest request,
        BegrepsforekomstTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var oppdatert = await register.AvvisAsync(id, bruker.Navn, ct);
            return oppdatert is null ? Results.NotFound(new { feil = $"Ingen forekomst med id '{id}'." }) : Results.Ok(BegrepsforekomstDto.FraEntitet(oppdatert));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("AvvisBegrepsforekomst");

// [Ny, kandidatside-runden, 2026-09-09, issue #216] Massegodkjenning/-avvisning — samme form som
// navnekandidater og virksomhetskandidater har hatt: server-side batch, per-rad-feilhåndtering, én
// ugyldig id stopper ikke resten. Begrepskandidatsiden var den eneste kandidatkøen uten.
//
// VirksomhetId gjelder HELE utvalget. Se DTO-kommentaren for hvorfor det ikke er per rad.
begrepsforekomster.MapPost("/godkjenn-batch", async (HttpRequest request, GodkjennBegrepsforekomsterBatchRequest body,
        BegrepsforekomstTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var rader = new List<BegrepsforekomstBatchRadDto>();
        foreach (var id in body.Ider)
        {
            try
            {
                var oppdatert = await register.GodkjennAsync(id, body.VirksomhetId, bruker.Navn, ct);
                rader.Add(oppdatert is null
                    ? new BegrepsforekomstBatchRadDto(id, false, $"Ingen forekomst med id '{id}'.", null)
                    : new BegrepsforekomstBatchRadDto(id, true, null, BegrepsforekomstDto.FraEntitet(oppdatert)));
            }
            catch (ArgumentException ex)
            {
                rader.Add(new BegrepsforekomstBatchRadDto(id, false, ex.Message, null));
            }
        }
        return Results.Ok(new BegrepsforekomstBatchResultatDto(rader));
    })
    .WithName("GodkjennBegrepsforekomsterBatch")
    .WithSummary("Massegodkjenning (#216) — oppretter ett begrep + én tagg per rad i ANGITT virksomhets register, med per-rad-feilhåndtering.");

begrepsforekomster.MapPost("/avvis-batch", async (HttpRequest request, BegrepsforekomstBatchRequest body,
        BegrepsforekomstTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var rader = new List<BegrepsforekomstBatchRadDto>();
        foreach (var id in body.Ider)
        {
            try
            {
                var oppdatert = await register.AvvisAsync(id, bruker.Navn, ct);
                rader.Add(oppdatert is null
                    ? new BegrepsforekomstBatchRadDto(id, false, $"Ingen forekomst med id '{id}'.", null)
                    : new BegrepsforekomstBatchRadDto(id, true, null, BegrepsforekomstDto.FraEntitet(oppdatert)));
            }
            catch (ArgumentException ex)
            {
                rader.Add(new BegrepsforekomstBatchRadDto(id, false, ex.Message, null));
            }
        }
        return Results.Ok(new BegrepsforekomstBatchResultatDto(rader));
    })
    .WithName("AvvisBegrepsforekomsterBatch");

begrepsforekomster.MapDelete("/{id:guid}", async (Guid id, BegrepsforekomstTjeneste register, CancellationToken ct) =>
    {
        try
        {
            return await register.HardslettAvvistAsync(id, ct) ? Results.NoContent() : Results.NotFound(new { feil = $"Ingen forekomst med id '{id}'." });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("HardslettAvvistBegrepsforekomst")
    .WithSummary("Kun 'Avvist'-rader kan hardslettes (samme begrunnelse som /api/virksomhet-kandidater: en 'Godkjent' " +
        "rad har en ekte tagg/et ekte begrep som ikke kan fjernes i etterkant).");

begrepsforekomster.MapDelete("/", async (Guid? rettskildeId, string? status,
        BegrepsforekomstTjeneste register, CancellationToken ct) =>
    {
        try
        {
            var antallSlettet = await register.HardslettAlleAvvisteAsync(rettskildeId, status, ct);
            return Results.Ok(new HardslettBegrepsforekomsterResultatDto(antallSlettet));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("HardslettAlleAvvisteBegrepsforekomster")
    .WithSummary("Massehardsletting, valgfritt filtrert på rettskilde (samme filterparametre som GET /) — KUN 'Avvist'-rader rammes.");

// ---------- Begrep-definisjon-relasjoner — «definert likt som» på tvers av forskrifter (issue #212) ----------
// Arbeidskø for FORESLÅTTE relasjoner mellom to begreps-FOREKOMSTER hvis definisjonstekst er eksakt lik
// etter normalisering (Johann, 2026-09-10) — se BegrepDefinisjonRelasjonTjeneste for hele resonnementet
// og den målte treffraten mot ekte M11-data. Samme kø-form (Venter/Godkjent/Avvist) som
// /api/begrepsforekomster over, men selve BEKREFTELSEN oppretter en rad i den ANDRE, bekreftede tabellen
// (BegrepDefinisjonRelasjonEntitet, mellom to BegrepEntitet-rader) — se GodkjennAsync.

var begrepDefinisjonRelasjoner = app.MapGroup("/api/begrep-definisjon-relasjoner").WithOpenApi();

begrepDefinisjonRelasjoner.MapGet("/", async (string? status, BegrepDefinisjonRelasjonTjeneste tjeneste, CancellationToken ct) =>
    {
        // Samme eksplisitte "utelatt = kun Venter, 'Alle' = ingen filter"-mønster som /api/begrepsforekomster.
        var effektivStatus = string.IsNullOrEmpty(status) ? "Venter" : status;
        var statusFilter = effektivStatus == "Alle" ? null : effektivStatus;
        var rader = await tjeneste.ListerMedForekomsterAsync(statusFilter, ct);
        return Results.Ok(rader.Select(r => BegrepDefinisjonRelasjonKandidatDto.FraEntitet(r.Kandidat, r.Fra, r.Til)));
    })
    .WithName("HentBegrepDefinisjonRelasjonKandidater")
    .WithSummary("Kandidatkø for «definert likt som»-forslag, med begge underliggende forekomster join'et inn. " +
        "status utelatt = kun 'Venter'; status='Alle' = ingen statusfilter.");

begrepDefinisjonRelasjoner.MapPost("/sveip", async (HttpRequest request,
        BegrepDefinisjonRelasjonTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        var resultat = await tjeneste.SveipAsync(bruker.Navn, ct: ct);
        return Results.Ok(new BegrepDefinisjonRelasjonSveipResultatDto(resultat.AntallGrupperFunnet, resultat.AntallNyeKandidater));
    })
    .WithName("SveipBegrepDefinisjonRelasjoner")
    .WithSummary("Grupperer alle Begrepsforekomster med satt Definisjon på eksakt normalisert tekst (issue #212) " +
        "og foreslår ett kandidatpar per par innenfor en gruppe som spenner over MER ENN ÉN rettskilde. Idempotent.");

begrepDefinisjonRelasjoner.MapPost("/{id:guid}/godkjenn", async (Guid id, HttpRequest request,
        BegrepDefinisjonRelasjonTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var oppdatert = await tjeneste.GodkjennAsync(id, bruker.Navn, ct);
            return oppdatert is null ? Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." }) : Results.Ok(new { oppdatert.Id, oppdatert.Status });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("GodkjennBegrepDefinisjonRelasjon")
    .WithSummary("Bekrefter relasjonen — krever at BEGGE underliggende forekomster allerede er godkjent til et " +
        "Begrep (se /api/begrepsforekomster/{id}/godkjenn). Oppretter den bekreftede relasjonen for BEGGE " +
        "retninger, idempotent (issue #212 akseptansekriterium 4).");

begrepDefinisjonRelasjoner.MapPost("/{id:guid}/avvis", async (Guid id, HttpRequest request,
        BegrepDefinisjonRelasjonTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null) return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        try
        {
            var oppdatert = await tjeneste.AvvisAsync(id, bruker.Navn, ct);
            return oppdatert is null ? Results.NotFound(new { feil = $"Ingen kandidat med id '{id}'." }) : Results.Ok(new { oppdatert.Id, oppdatert.Status });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("AvvisBegrepDefinisjonRelasjon");

// ---------- Datasett (docs/03-domenemodell.md §1.6) — byggesteg 4, minimal, kun lesing ----------

app.MapGet("/api/datasett", async (RegelIdeDbContext db) =>
        Results.Ok((await db.Datasett.OrderBy(d => d.Felt).ToListAsync()).Select(DatasettDto.FraEntitet)))
    .WithOpenApi()
    .WithName("HentDatasett")
    .WithSummary("Lister datasett (§1.6, minimal — full skjerm er byggesteg 6). Seedet, ingen opprett-UI ennå.");

app.MapGet("/api/datasett/{id:guid}/verdier", async (Guid id, DatasettregisterTjeneste register, CancellationToken ct) =>
        Results.Ok((await register.HentVerdierAsync(id, ct)).Select(DatasettVerdiDto.FraEntitet)))
    .WithOpenApi()
    .WithName("HentDatasettVerdier")
    .WithSummary("Lister kommunale/nasjonale parameterverdier for et datasett-felt (docs/12-fasit-handbok-leveranse.md dimensjon C).");

app.MapPost("/api/datasett/{id:guid}/verdier", async (Guid id, HttpRequest request, SettDatasettVerdiRequest body,
        DatasettregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var v = await register.SettVerdiAsync(id, body.VirksomhetId, body.VerdiJson, body.Kilde, bruker.Navn, ct);
            return Results.Ok(DatasettVerdiDto.FraEntitet(v));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithOpenApi()
    .WithName("SettDatasettVerdi")
    .WithSummary("Setter (upsert) en kommunal eller nasjonal (VirksomhetId=null) parameterverdi.");

app.MapDelete("/api/datasett/verdier/{verdiId:guid}", async (Guid verdiId, DatasettregisterTjeneste register, CancellationToken ct) =>
        await register.FjernVerdiAsync(verdiId, ct) ? Results.NoContent() : Results.NotFound(new { feil = $"Ingen verdi med id '{verdiId}'." }))
    .WithOpenApi()
    .WithName("FjernDatasettVerdi")
    .WithSummary("Fjerner en parameterverdi.");

// ---------- Vilkårstre-kommentarer (docs/12-fasit-handbok-leveranse.md "Hovedfunn" + dimensjon A) ----------

var vilkarstreKommentarer = app.MapGroup("/api/vilkarstre-kommentarer").WithOpenApi();

vilkarstreKommentarer.MapGet("/", async (string malType, Guid malId, VilkarstreKommentarTjeneste tjeneste, CancellationToken ct) =>
        Results.Ok((await tjeneste.HentForNodeAsync(malType, malId, ct)).Select(VilkarstreKommentarDto.FraEntitet)))
    .WithName("HentVilkarstreKommentarer")
    .WithSummary("Lister veiledningskommentarer for en vilkårstre-node (?malType=vilkar|regelnode|unntak&malId=).");

vilkarstreKommentarer.MapPost("/", async (HttpRequest request, OpprettVilkarstreKommentarRequest body,
        VilkarstreKommentarTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var k = await tjeneste.OpprettAsync(bruker.VirksomhetId, body.MalType, body.MalId, body.Dokumenttype, body.TekstHtml, bruker.Navn, ct);
            return Results.Created($"/api/vilkarstre-kommentarer/{k.Id}", VilkarstreKommentarDto.FraEntitet(k));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OpprettVilkarstreKommentar")
    .WithSummary("Legger til en veiledningskommentar på en vilkårstre-node.");

vilkarstreKommentarer.MapPut("/{id:guid}", async (Guid id, HttpRequest request, OppdaterVilkarstreKommentarRequest body,
        VilkarstreKommentarTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var k = await tjeneste.OppdaterAsync(id, body.Dokumenttype, body.TekstHtml, bruker.Navn, ct);
            return k is null ? Results.NotFound(new { feil = $"Ingen kommentar med id '{id}'." }) : Results.Ok(VilkarstreKommentarDto.FraEntitet(k));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OppdaterVilkarstreKommentar")
    .WithSummary("Redigerer en veiledningskommentar.");

vilkarstreKommentarer.MapDelete("/{id:guid}", async (Guid id, VilkarstreKommentarTjeneste tjeneste, CancellationToken ct) =>
        await tjeneste.SlettAsync(id, ct) ? Results.NoContent() : Results.NotFound(new { feil = $"Ingen kommentar med id '{id}'." }))
    .WithName("SlettVilkarstreKommentar")
    .WithSummary("Fjerner en veiledningskommentar.");

vilkarstreKommentarer.MapPost("/{id:guid}/flytt", async (Guid id, HttpRequest request, FlyttVilkarstreKommentarRequest body,
        VilkarstreKommentarTjeneste tjeneste, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var k = await tjeneste.FlyttAsync(id, body.Retning, bruker.Navn, ct);
            return Results.Ok(VilkarstreKommentarDto.FraEntitet(k));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("FlyttVilkarstreKommentar")
    .WithSummary("Flytter en kommentar én posisjon opp/ned blant søsknene sine (bytter Rekkefolge med naboen, aldri en fritt satt verdi).");

// ---------- Vilkårregister (docs/03-domenemodell.md §1.8) — byggesteg 4 runde 1 ----------

var vilkar = app.MapGroup("/api/vilkar").WithOpenApi();

vilkar.MapGet("/", async (HttpRequest request, Guid? tjenesteId, VilkarregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        return Results.Ok((await register.ListerForAsync(bruker.VirksomhetId, tjenesteId, ct)).Select(VilkarDto.FraEntitet));
    })
    .WithName("HentVilkar")
    .WithSummary("Lister virksomhetens egne vilkår (produktkrav kap. 3.4). ?tjenesteId= filtrerer på identifisert tjeneste.");

vilkar.MapGet("/{id:guid}", async (Guid id, VilkarregisterTjeneste register, CancellationToken ct) =>
    {
        var v = await register.FinnAsync(id, ct);
        return v is null ? Results.NotFound(new { feil = $"Ingen vilkår med id '{id}'." }) : Results.Ok(VilkarDto.FraEntitet(v));
    })
    .WithName("HentEttVilkar")
    .WithSummary("Henter ett vilkår.");

vilkar.MapPost("/", async (HttpRequest request, VilkarRequest body, VilkarregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var v = await register.OpprettAsync(bruker.VirksomhetId, body.Tittel, body.Beskrivelse, body.GeneriskMal,
                body.Vilkarstype, body.GjelderRolle, body.JuridiskGrunnlag, body.BegrepId, body.Vurderingstype,
                body.ParametreJson, body.SkjonnsgrunnlagBegrepId, body.Skjonnsmomenter, body.KreverDokumentasjon,
                body.Eskaleringsrolle, body.VeiledningTilBruker, body.VeiledningTilSaksbehandler, body.ErFormel,
                body.FormelBeskrivelse, body.TjenesteId, bruker.Navn, ct);
            return Results.Created($"/api/vilkar/{v.Id}", VilkarDto.FraEntitet(v));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OpprettVilkar")
    .WithSummary("Oppretter et nytt vilkår (utkast).");

vilkar.MapPut("/{id:guid}", async (Guid id, HttpRequest request, VilkarRequest body, VilkarregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var v = await register.OppdaterAsync(id, body.Tittel, body.Beskrivelse, body.GeneriskMal, body.Vilkarstype,
                body.GjelderRolle, body.JuridiskGrunnlag, body.BegrepId, body.Vurderingstype, body.ParametreJson,
                body.SkjonnsgrunnlagBegrepId, body.Skjonnsmomenter, body.KreverDokumentasjon, body.Eskaleringsrolle,
                body.VeiledningTilBruker, body.VeiledningTilSaksbehandler, body.ErFormel, body.FormelBeskrivelse,
                body.TjenesteId, bruker.Navn, ct);
            return v is null ? Results.NotFound(new { feil = $"Ingen vilkår med id '{id}'." }) : Results.Ok(VilkarDto.FraEntitet(v));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OppdaterVilkar")
    .WithSummary("Oppdaterer et vilkår.");

vilkar.MapPost("/{id:guid}/status", async (Guid id, HttpRequest request, SettStatusRequest body, VilkarregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var v = await register.SettStatusAsync(id, body.Status, bruker.Navn, ct);
            return v is null ? Results.NotFound(new { feil = $"Ingen vilkår med id '{id}'." }) : Results.Ok(VilkarDto.FraEntitet(v));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("SettVilkarStatus")
    .WithSummary("Endrer status (§3.1 i domenemodellen).");

vilkar.MapGet("/{id:guid}/input", async (Guid id, VilkarregisterTjeneste register, CancellationToken ct) =>
        Results.Ok((await register.InputForAsync(id, ct)).Select(DatasettDto.FraEntitet)))
    .WithName("HentVilkarInput")
    .WithSummary("Lister vilkårets input-datasett.");

vilkar.MapPost("/{id:guid}/input", async (Guid id, LeggTilVilkarInputRequest body, VilkarregisterTjeneste register, CancellationToken ct) =>
    {
        try
        {
            var d = await register.LeggTilInputAsync(id, body.DatasettId, ct);
            return Results.Created($"/api/vilkar/{id}/input", DatasettDto.FraEntitet(d));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("LeggTilVilkarInput")
    .WithSummary("Kobler et datasett som input til vilkåret.");

vilkar.MapDelete("/{id:guid}/input/{datasettId:guid}", async (Guid id, Guid datasettId, VilkarregisterTjeneste register, CancellationToken ct) =>
        await register.FjernInputAsync(id, datasettId, ct) ? Results.NoContent() : Results.NotFound(new { feil = "Fant ingen slik input-kobling." }))
    .WithName("FjernVilkarInput")
    .WithSummary("Fjerner en input-datasett-kobling fra vilkåret.");

vilkar.MapGet("/{id:guid}/historikk", async (Guid id, RegelIdeDbContext db) =>
        Results.Ok((await db.Proveniens.Where(p => p.EntitetType == "vilkar" && p.EntitetId == id)
            .OrderByDescending(p => p.Dato).ToListAsync()).Select(ProveniensDto.FraEntitet)))
    .WithName("HentVilkarHistorikk")
    .WithSummary("Proveniens for vilkåret.");

// ---------- Regelnoderegister (docs/03-domenemodell.md §1.9) — byggesteg 4 runde 1 ----------

var regelnoder = app.MapGroup("/api/regelnoder").WithOpenApi();

regelnoder.MapGet("/", async (HttpRequest request, RegelnoderegisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        return Results.Ok((await register.ListerForAsync(bruker.VirksomhetId, ct)).Select(RegelnodeDto.FraEntitet));
    })
    .WithName("HentRegelnoder")
    .WithSummary("Lister virksomhetens egne regelnoder.");

regelnoder.MapGet("/{id:guid}", async (Guid id, RegelnoderegisterTjeneste register, CancellationToken ct) =>
    {
        var r = await register.FinnAsync(id, ct);
        return r is null ? Results.NotFound(new { feil = $"Ingen regelnode med id '{id}'." }) : Results.Ok(RegelnodeDto.FraEntitet(r));
    })
    .WithName("HentEnRegelnode")
    .WithSummary("Henter én regelnode.");

regelnoder.MapPost("/", async (HttpRequest request, RegelnodeRequest body, RegelnoderegisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var r = await register.OpprettAsync(bruker.VirksomhetId, body.Tittel, body.Beskrivelse, body.GeneriskMal,
                body.BarnOperator, body.UtdataNavn, body.UtdataType, body.ErRotnode, body.JuridiskGrunnlag,
                body.InnvilgelseTekst, body.AvslagTekst, bruker.Navn, ct);
            return Results.Created($"/api/regelnoder/{r.Id}", RegelnodeDto.FraEntitet(r));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OpprettRegelnode")
    .WithSummary("Oppretter en ny regelnode (utkast).");

regelnoder.MapPut("/{id:guid}", async (Guid id, HttpRequest request, RegelnodeRequest body, RegelnoderegisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var r = await register.OppdaterAsync(id, body.Tittel, body.Beskrivelse, body.GeneriskMal, body.UtdataNavn,
                body.UtdataType, body.JuridiskGrunnlag, body.InnvilgelseTekst, body.AvslagTekst, bruker.Navn, ct);
            return r is null ? Results.NotFound(new { feil = $"Ingen regelnode med id '{id}'." }) : Results.Ok(RegelnodeDto.FraEntitet(r));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OppdaterRegelnode")
    .WithSummary("Oppdaterer en regelnode.");

regelnoder.MapPut("/{id:guid}/operator", async (Guid id, HttpRequest request, SettOperatorRequest body, RegelnoderegisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var r = await register.SettOperatorAsync(id, body.BarnOperator, bruker.Navn, ct);
            return r is null ? Results.NotFound(new { feil = $"Ingen regelnode med id '{id}'." }) : Results.Ok(RegelnodeDto.FraEntitet(r));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("SettRegelnodeOperator")
    .WithSummary("Endrer barn_operator (OG/ELLER/IKKE, AK-3.4.2).");

regelnoder.MapPost("/{id:guid}/status", async (Guid id, HttpRequest request, SettStatusRequest body, RegelnoderegisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var r = await register.SettStatusAsync(id, body.Status, bruker.Navn, ct);
            return r is null ? Results.NotFound(new { feil = $"Ingen regelnode med id '{id}'." }) : Results.Ok(RegelnodeDto.FraEntitet(r));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("SettRegelnodeStatus")
    .WithSummary("Endrer status (§3.1 i domenemodellen).");

regelnoder.MapGet("/{id:guid}/barn", async (Guid id, RegelnoderegisterTjeneste register, CancellationToken ct) =>
        Results.Ok((await register.BarnForAsync(id, ct)).Select(RegelnodeBarnDto.FraEntitet)))
    .WithName("HentRegelnodeBarn")
    .WithSummary("Lister regelnodens barn (Vilkår- eller Regelnode-referanser).");

regelnoder.MapPost("/{id:guid}/barn", async (Guid id, KobleBarnRequest body, RegelnoderegisterTjeneste register, CancellationToken ct) =>
    {
        try
        {
            var b = await register.KobleBarnAsync(id, body.BarnType, body.BarnId, ct);
            return Results.Created($"/api/regelnoder/{id}/barn", RegelnodeBarnDto.FraEntitet(b));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KobleRegelnodeBarn")
    .WithSummary("Kobler et barn (Vilkår eller Regelnode) til regelnoden — validerer DAG (AK-3.4.6, INV-7).");

regelnoder.MapDelete("/{id:guid}/barn/{barnType}/{barnId:guid}", async (Guid id, string barnType, Guid barnId, RegelnoderegisterTjeneste register, CancellationToken ct) =>
        await register.FjernBarnAsync(id, barnType, barnId, ct) ? Results.NoContent() : Results.NotFound(new { feil = "Fant ingen slik barn-kobling." }))
    .WithName("FjernRegelnodeBarn")
    .WithSummary("Fjerner en barn-kobling fra regelnoden.");

regelnoder.MapGet("/{id:guid}/historikk", async (Guid id, RegelIdeDbContext db) =>
        Results.Ok((await db.Proveniens.Where(p => p.EntitetType == "regelnode" && p.EntitetId == id)
            .OrderByDescending(p => p.Dato).ToListAsync()).Select(ProveniensDto.FraEntitet)))
    .WithName("HentRegelnodeHistorikk")
    .WithSummary("Proveniens for regelnoden.");

// ---------- Unntaksregister (docs/03-domenemodell.md §1.10) — byggesteg 4 runde 1 ----------

var unntak = app.MapGroup("/api/unntak").WithOpenApi();

unntak.MapGet("/", async (HttpRequest request, UnntaksregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        return Results.Ok((await register.ListerForAsync(bruker.VirksomhetId, ct)).Select(UnntakDto.FraEntitet));
    })
    .WithName("HentUnntak")
    .WithSummary("Lister virksomhetens egne unntak.");

unntak.MapGet("/{id:guid}", async (Guid id, UnntaksregisterTjeneste register, CancellationToken ct) =>
    {
        var u = await register.FinnAsync(id, ct);
        return u is null ? Results.NotFound(new { feil = $"Ingen unntak med id '{id}'." }) : Results.Ok(UnntakDto.FraEntitet(u));
    })
    .WithName("HentEttUnntak")
    .WithSummary("Henter ett unntak.");

unntak.MapPost("/", async (HttpRequest request, OpprettUnntakRequest body, UnntaksregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var u = await register.OpprettAsync(bruker.VirksomhetId, body.Tittel, body.Beskrivelse, body.GjelderRegelId,
                body.BetingelseType, body.BetingelseId, body.JuridiskGrunnlag, bruker.Navn, ct);
            return Results.Created($"/api/unntak/{u.Id}", UnntakDto.FraEntitet(u));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OpprettUnntak")
    .WithSummary("Oppretter et unntak — krever gjelderRegelId og betingelse (INV-3/INV-4).");

unntak.MapPut("/{id:guid}", async (Guid id, HttpRequest request, OppdaterUnntakRequest body, UnntaksregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var u = await register.OppdaterAsync(id, body.Tittel, body.Beskrivelse, body.JuridiskGrunnlag, bruker.Navn, ct);
            return u is null ? Results.NotFound(new { feil = $"Ingen unntak med id '{id}'." }) : Results.Ok(UnntakDto.FraEntitet(u));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OppdaterUnntak")
    .WithSummary("Oppdaterer et unntak (tittel/beskrivelse/juridisk grunnlag — ikke gjelder_regel/betingelse).");

unntak.MapPost("/{id:guid}/status", async (Guid id, HttpRequest request, SettStatusRequest body, UnntaksregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var u = await register.SettStatusAsync(id, body.Status, bruker.Navn, ct);
            return u is null ? Results.NotFound(new { feil = $"Ingen unntak med id '{id}'." }) : Results.Ok(UnntakDto.FraEntitet(u));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("SettUnntakStatus")
    .WithSummary("Endrer status (§3.1 i domenemodellen).");

unntak.MapGet("/{id:guid}/historikk", async (Guid id, RegelIdeDbContext db) =>
        Results.Ok((await db.Proveniens.Where(p => p.EntitetType == "unntak" && p.EntitetId == id)
            .OrderByDescending(p => p.Dato).ToListAsync()).Select(ProveniensDto.FraEntitet)))
    .WithName("HentUnntakHistorikk")
    .WithSummary("Proveniens for unntaket.");

// ---------- Vilkårstre-kobling på Tjeneste (byggesteg 4 — lukker gapet fra byggesteg 2) ----------

tjenester.MapPost("/{id:guid}/rotnode", async (Guid id, HttpRequest request, SettRotnodeRequest body, TjenesteregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var t = await register.SettRotnodeAsync(id, bruker.VirksomhetId, body.RegelnodeId, ct);
            return t is null ? Results.NotFound(new { feil = $"Ingen tjeneste med id '{id}'." }) : Results.Ok(TjenesteDto.FraEntitet(t));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("SettTjenesteRotnode")
    .WithSummary("Kobler tjenesten til rotnoden i sitt vilkårstre (byggesteg 4).");

tjenester.MapDelete("/{id:guid}/rotnode", async (Guid id, HttpRequest request, TjenesteregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        var t = await register.FjernRotnodeAsync(id, bruker.VirksomhetId, ct);
        return t is null ? Results.NotFound(new { feil = $"Ingen tjeneste med id '{id}'." }) : Results.Ok(TjenesteDto.FraEntitet(t));
    })
    .WithName("FjernTjenesteRotnode")
    .WithSummary("Fjerner koblingen til rotnoden (selve regelnoden slettes ikke) — gjør en feilaktig opprettelse reversibel.");

tjenester.MapGet("/{id:guid}/veiledning", async (Guid id, Guid? virksomhetId, VeiledningRepository repo, CancellationToken ct) =>
    {
        var veiledning = await repo.ByggAsync(id, virksomhetId, ct);
        return veiledning is null
            ? Results.NotFound(new { feil = $"Tjenesten '{id}' finnes ikke, eller har ingen rotnode i vilkårstreet." })
            : Results.Ok(veiledning);
    })
    .WithName("HentTjenesteVeiledning")
    .WithSummary(
        "Vilkårstreet rendret som en tjenestesentrert veiledning i beslutningsorden " +
        "(docs/12-fasit-handbok-leveranse.md \"Hovedfunn\"). ?virksomhetId= velger hvilken kommunes " +
        "datasett-verdier som vises — utelatt/ingen treff faller tilbake til den nasjonale standardverdien.");

// ---------- Hendelseregister (docs/03-domenemodell.md §1.5, docs/13-backlog.md §2.1) ----------

var hendelser = app.MapGroup("/api/hendelser").WithOpenApi();

hendelser.MapGet("/", async (HttpRequest request, HendelseregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        var liste = await register.ListerAsync(bruker?.VirksomhetId, ct);
        return Results.Ok(liste.Select(HendelseDto.FraEntitet));
    })
    .WithName("HentHendelser")
    .WithSummary("Lister nasjonale/delte hendelser pluss (hvis en gyldig testbruker er valgt) virksomhetens egne lokale hendelser.");

hendelser.MapPost("/", async (HttpRequest request, HendelseRequest body, HendelseregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            var h = await register.OpprettAsync(bruker.VirksomhetId, body.Navn, body.Type, body.Beskrivelse, bruker.Navn, ct);
            return Results.Created($"/api/hendelser/{h.Id}", HendelseDto.FraEntitet(h));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OpprettHendelse")
    .WithSummary("Oppretter en ny hendelse, virksomhetseid (satt VirksomhetId) — nasjonale/delte hendelser opprettes ikke via denne v1-flyten.");

tjenester.MapGet("/{id:guid}/hendelser", async (Guid id, HendelseregisterTjeneste register, CancellationToken ct) =>
        Results.Ok((await register.ListerForTjenesteAsync(id, ct)).Select(HendelseDto.FraEntitet)))
    .WithName("HentTjenesteHendelser")
    .WithSummary("Lister hendelsene som klassifiserer denne tjenesten (cpsv:isClassifiedBy — symmetrisk, ingen retning).");

tjenester.MapPost("/{id:guid}/hendelser", async (Guid id, KobleHendelseRequest body, HendelseregisterTjeneste register, CancellationToken ct) =>
    {
        try
        {
            await register.KobleTilTjenesteAsync(id, body.HendelseId, ct);
            return Results.Ok((await register.ListerForTjenesteAsync(id, ct)).Select(HendelseDto.FraEntitet));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("KobleTjenesteHendelse")
    .WithSummary("Klassifiserer tjenesten ved en hendelse.");

tjenester.MapDelete("/{id:guid}/hendelser/{hendelseId:guid}", async (Guid id, Guid hendelseId, HendelseregisterTjeneste register, CancellationToken ct) =>
        await register.FjernFraTjenesteAsync(id, hendelseId, ct)
            ? Results.NoContent()
            : Results.NotFound(new { feil = "Fant ingen slik klassifisering." }))
    .WithName("FjernTjenesteHendelse")
    .WithSummary("Fjerner klassifiseringen (selve hendelsen slettes ikke).");

// ---------- Tjenesteavhengighetregister (docs/03-domenemodell.md §1.5, docs/13-backlog.md §2.1) ----------

tjenester.MapGet("/{id:guid}/avhengigheter", async (Guid id, TjenesteavhengighetregisterTjeneste register, CancellationToken ct) =>
        Results.Ok((await register.HentForTjenesteAsync(id, ct)).Select(TjenesteavhengighetDto.FraVisning)))
    .WithName("HentTjenesteavhengigheter")
    .WithSummary(
        "Lister tjenestens avhengigheter i BEGGE retninger (der tjenesten er Fra, og der den er Til) " +
        "med ferdig beregnet visningstekst — ett rettet kant per relasjon, ingen duplisert lagring.");

// ---------- Tjenestereise-graf (2026-08-28) — multi-hop, for interaktiv visualisering ----------

tjenester.MapGet("/{id:guid}/avhengighetsgraf", async (
        Guid id, int? dybde, bool? inkluderHandlinger, string? livshendelse,
        TjenestereiseGrafTjeneste graftjeneste, CancellationToken ct) =>
    {
        var resultat = await graftjeneste.ByggAsync(id, dybde ?? 2, inkluderHandlinger ?? false, livshendelse, ct);
        return resultat is null
            ? Results.NotFound(new { feil = $"Ingen tjeneste med id '{id}'." })
            : Results.Ok(AvhengighetsgrafDto.FraGraf(resultat));
    })
    .WithName("HentTjenestereiseGraf")
    .WithSummary(
        $"Multi-hop (BFS, maks {TjenestereiseGrafTjeneste.MaksDybde} hopp) traversering av " +
        "tjenesteavhengigheter fra ett sentrum, til interaktiv graf-visning. ?dybde=1-5 (default 2), " +
        "?inkluderHandlinger=true legger på hver synlig tjenestes handlinger som egne noder (IKKE en " +
        "del av dybde-telling), ?livshendelse=<verdi> filtrerer bort tjenester uten akkurat den " +
        "livshendelsen (sentrum vises alltid uansett filter). Eksterne referanser traverseres ikke " +
        "videre (ingen ekte Tjeneste-rad å hente fra).");

tjenester.MapGet("/livshendelser", async (TjenestereiseGrafTjeneste graftjeneste, CancellationToken ct) =>
        Results.Ok(await graftjeneste.DistinkteLivshendelserAsync(ct)))
    .WithName("HentDistinkteLivshendelser")
    .WithSummary(
        "Alle distinkte livshendelse-verdier faktisk i bruk på tvers av tjenester — INGEN kodeliste " +
        "finnes (fri text[]), til bruk i graf-sidens filter-nedtrekk.");

// ---------- Tjenesteeksport (2026-08-20) — ett samlet JSON-dokument for én tjeneste ----------

tjenester.MapGet("/{id:guid}/eksport", async (Guid id, TjenesteEksportTjeneste eksport, CancellationToken ct) =>
    {
        var resultat = await eksport.EksporterAsync(id, ct);
        if (resultat is null) return Results.NotFound(new { feil = $"Ingen tjeneste med id '{id}'." });

        return Results.Ok(new TjenesteEksportDto(
            TjenesteDto.FraEntitet(resultat.Tjeneste), resultat.VirksomhetNavn,
            resultat.Regelverksreferanser.Select(TjenesteRegelverksreferanseDto.FraEntitet).ToList(),
            resultat.Hendelser.Select(HendelseDto.FraEntitet).ToList(),
            resultat.Avhengigheter.Select(TjenesteavhengighetDto.FraVisning).ToList(),
            resultat.EksportertTidspunkt));
    })
    .WithName("EksporterTjeneste")
    .WithSummary(
        "Ett samlet JSON-dokument for tjenestens KJERNEMODELL — egenskaper, regelverksreferanser, " +
        "hendelser og tjenesteavhengigheter (inkl. eksterne plassholder-referanser). BEVISST uten " +
        "vilkårstre (egen, senere avklaring). Rent sammensatt leseendepunkt, ingen egen lagret representasjon.");

tjenester.MapGet("/{id:guid}/modelleksport", async (Guid id, RettighetModellEksportTjeneste eksport, CancellationToken ct) =>
    {
        var resultat = await eksport.EksporterAsync(id, ct);
        return resultat is null
            ? Results.NotFound(new { feil = $"Ingen tjeneste med id '{id}'." })
            : Results.Text(resultat.ToJsonString(new JsonSerializerOptions { WriteIndented = true }), "application/json");
    })
    .WithName("EksporterRettighetModell")
    .WithSummary(
        "Eksporterer én Rettighet (Tjeneste) formet EKSAKT som rettigheter[]-elementene i den " +
        "hånd-modellerte serveringsbevilling-modell-forslag.json — snake_case feltnavn, samme " +
        "nøsting (innhold/regelverksreferanser/handlinger/avhengigheter). Til bruk i modell-vs-app " +
        "verifisering, ikke et alternativ til /eksport (som er det flate CPSV-dokumentet). Se " +
        "søsken-endepunktene under for flertalls-eksport og JSON Schema.");

tjenester.MapGet("/modelleksport", async (Guid[]? ids, Guid? virksomhetId, RettighetModellEksportTjeneste eksport, RegelIdeDbContext db, CancellationToken ct) =>
    {
        IReadOnlyList<Guid> tjenesteIder;
        if (virksomhetId is { } vid)
        {
            tjenesteIder = await db.Tjenester
                .Where(t => t.VirksomhetId == vid && t.Entitetsstatus == "gjeldende")
                .Select(t => t.Id).ToListAsync(ct);
        }
        else if (ids is { Length: > 0 })
        {
            tjenesteIder = ids;
        }
        else
        {
            return Results.BadRequest(new { feil = "Oppgi enten 'ids' (én eller flere) eller 'virksomhetId'. Ingen gjettet fallback." });
        }

        var resultat = await eksport.EksporterFlereAsync(tjenesteIder, ct);
        return Results.Text(resultat.ToJsonString(new JsonSerializerOptions { WriteIndented = true }), "application/json");
    })
    .WithName("EksporterRettighetModellFlere")
    .WithSummary(
        "Eksporterer et SETT av rettigheter i ett dokument: { rettigheter: [...] }, samme form per " +
        "element som enkelt-eksporten over. ?ids=<guid>&ids=<guid>... eksporterer akkurat de oppgitte " +
        "(ukjente/slettede ider hoppes stille over); ?virksomhetId=<guid> eksporterer ALLE gjeldende " +
        "tjenester for den virksomheten (ids ignoreres da). Nøyaktig én av delene må oppgis.");

tjenester.MapGet("/modelleksport/schema", () =>
        Results.Text(TjenesteModellSkjema.Bygg().ToJsonString(new JsonSerializerOptions { WriteIndented = true }), "application/schema+json"))
    .WithName("HentTjenesteModellSkjema")
    .WithSummary(
        "JSON Schema (draft 2020-12) for formen begge modelleksport-endepunktene over produserer — " +
        "beskriver felt, formål og gyldige verdier for kodefelt (status/type/handlingstype/rel/osv.), " +
        "for både mennesker og KI-agenter. Dette er per i dag KUN eksportformatet, ingen importmotpart.");

tjenester.MapPost("/{id:guid}/avhengigheter", async (Guid id, HttpRequest request, TjenesteavhengighetRequest body, TjenesteavhengighetregisterTjeneste register, RegelIdeDbContext db, CancellationToken ct) =>
    {
        var bruker = await GjeldendeBrukerTjeneste.FinnAsync(request, db, ct);
        if (bruker is null)
        {
            return GjeldendeBrukerTjeneste.IkkeInnloggetSvar(request);
        }
        try
        {
            await register.OpprettAsync(
                bruker.VirksomhetId, id, body.TilTjenesteId, body.Rel, body.HendelseId, body.Beskrivelse, bruker.Navn,
                body.TilOrganisasjonsnummer, body.TilNavn, body.TilUrl, ct);
            return Results.Ok((await register.HentForTjenesteAsync(id, ct)).Select(TjenesteavhengighetDto.FraVisning));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { feil = ex.Message });
        }
    })
    .WithName("OpprettTjenesteavhengighet")
    .WithSummary("Oppretter en rettet avhengighet FRA denne tjenesten TIL en annen.");

tjenester.MapDelete("/avhengigheter/{avhengighetId:guid}", async (Guid avhengighetId, TjenesteavhengighetregisterTjeneste register, CancellationToken ct) =>
        await register.SlettAsync(avhengighetId, ct) ? Results.NoContent() : Results.NotFound(new { feil = $"Ingen avhengighet med id '{avhengighetId}'." }))
    .WithName("SlettTjenesteavhengighet")
    .WithSummary("Sletter en tjenesteavhengighet.");

// SPA-ruting: /rettskilder/{id} o.l. er klientruter uten motstykke på serveren, så alt som
// ikke traff et API-endepunkt eller en fil sendes til index.html. Gjør ingenting når wwwroot
// er tom (utviklingsoppsettet, der Vite serverer klienten selv).
//
// Vi serverer innholdet selv i stedet for MapFallbackToFile, fordi <base href> må settes til
// sti-prefikset. Klientens asset- og API-URL-er er relative (vite base: './'), og løses mot
// denne. Uten omskrivingen ville en reload på /{org}/{app}/vilkarstre løst «assets/...» mot
// .../vilkarstre/ og gitt 404 — nettopp det man ikke oppdager ved bare å laste forsiden.
var indeksfil = Path.Combine(app.Environment.WebRootPath ?? "", "index.html");
if (File.Exists(indeksfil))
{
    var indeksinnhold = Stiprefiks.SettBaseHref(File.ReadAllText(indeksfil), stiprefiks);

    app.MapFallback(() => Results.Content(indeksinnhold, "text/html", Encoding.UTF8));
}

// [Ny, issue #313 / #374] Kroppen til «avvis» er valgfri: eldre klienter sender ingen (og JsonContent sendes chunked, uten Content-Length).
static async Task<AvvisStrukturkantRequest?> LesValgfriAvvisningAsync(HttpRequest request, CancellationToken ct)
{
    if (!request.HasJsonContentType()) return null;
    try { return await request.ReadFromJsonAsync<AvvisStrukturkantRequest>(ct); }
    catch (JsonException) { return null; }
}

app.Run();

public partial class Program; // synlig for WebApplicationFactory<Program> i integrasjonstester
