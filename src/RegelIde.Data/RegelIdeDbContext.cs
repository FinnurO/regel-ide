using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace RegelIde.Data;

/// <summary>
/// Lagrer <see cref="DateTimeOffset"/> som UTC-ticks. Brukes KUN på SQLite-profilen.
/// <para>
/// SQLite har ingen dato-type, og EF Core nekter å oversette både ORDER BY og sammenligning på
/// <c>DateTimeOffset</c> — <c>NotSupportedException</c>, ikke stille degradering. Det ville tatt
/// ned proveniens-/historikk-endepunktene, som sorterer på <c>dato</c>.
/// </para>
/// <para>
/// Merk at EF Core sin innebygde <c>DateTimeOffsetToBinaryConverter</c> IKKE kan brukes her: den
/// pakker offset inn i verdien, slik at sorteringen følger lokal veggklokke i stedet for faktisk
/// tidspunkt. Den kaster ikke — den gir stille feil rekkefølge, som er verre. <c>UtcTicks</c> er
/// monotont i faktisk tid uansett offset.
/// </para>
/// <para>
/// Verdien leses tilbake som UTC. Det er ufarlig her fordi all kode setter tidsstempler med
/// <c>DateTimeOffset.UtcNow</c> — det finnes ingen lokal offset å miste.
/// </para>
/// </summary>
internal sealed class UtcTicksKonverter() : ValueConverter<DateTimeOffset, long>(
    verdi => verdi.UtcTicks,
    ticks => new DateTimeOffset(ticks, TimeSpan.Zero));

internal static class ModellByggerUtvidelser
{
    /// <summary>
    /// <c>now()</c> som databasestandard på Postgres. På SQLite droppes standardverdien: funksjonen
    /// finnes ikke der, og <c>CURRENT_TIMESTAMP</c> gir en streng uten offset som ikke leses trygt
    /// tilbake til <see cref="DateTimeOffset"/>. Applikasjonen setter uansett verdien selv overalt.
    /// </summary>
    public static PropertyBuilder<DateTimeOffset> StandardNaa(this PropertyBuilder<DateTimeOffset> p, bool sqlite) =>
        sqlite ? p : p.HasDefaultValueSql("now()");
}

public sealed class RegelIdeDbContext(DbContextOptions<RegelIdeDbContext> options) : DbContext(options)
{
    public DbSet<Virksomhet> Virksomheter => Set<Virksomhet>();
    public DbSet<VirksomhetNettsideEntitet> VirksomhetNettsider => Set<VirksomhetNettsideEntitet>();
    // [FJERNET, issue #311] Myndighetstildelinger og GruppeMedlemskap — se Strukturkanter under.
    // [Ny, issue #311 «Strukturmodell 6»] Én typestyrt kanttabell for alle strukturutsagn (docs/33 §4.3).
    public DbSet<StrukturkantEntitet> Strukturkanter => Set<StrukturkantEntitet>();
    // [Ny, issue #367] Premissene for avledede utsagn — se StrukturkantPremissEntitet.
    public DbSet<StrukturkantPremissEntitet> StrukturkantPremisser => Set<StrukturkantPremissEntitet>();
    // [Ny, Johanns avgjørelse S1 på #397] Senere vedtak som bekrefter en kant — se StrukturkantBekreftelseEntitet.
    public DbSet<StrukturkantBekreftelseEntitet> StrukturkantBekreftelser => Set<StrukturkantBekreftelseEntitet>();
    // [Ny, issue #378] Hva en generisk navneform betyr per rettskilde — se NavneformBindingEntitet.
    public DbSet<NavneformBindingEntitet> NavneformBindinger => Set<NavneformBindingEntitet>();
    /// <summary>[Ny, issue #385] Aktørtype som modellutsagn (forslag, grunnlag, godkjenning).</summary>
    public DbSet<AktortypeUtsagnEntitet> AktortypeUtsagn => Set<AktortypeUtsagnEntitet>();
    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-08] Aktør koblet til en enhet i Forvaltningsdatabasen som ekstern dokumentasjon.</summary>
    public DbSet<VirksomhetEksternReferanseEntitet> VirksomhetEksterneReferanser => Set<VirksomhetEksternReferanseEntitet>();
    public DbSet<VirksomhetKandidatEntitet> VirksomhetKandidater => Set<VirksomhetKandidatEntitet>();
    public DbSet<NavnekandidatEntitet> Navnekandidater => Set<NavnekandidatEntitet>();
    // [Ny, issue #203 pkt. 4] Korreksjonsregler (RettskildeId, opprinnelig tekst) → korrigert tekst.
    public DbSet<NavnekandidatKorreksjonEntitet> NavnekandidatKorreksjoner => Set<NavnekandidatKorreksjonEntitet>();
    public DbSet<EksternNavneoppslagCacheEntitet> EksternNavneoppslagCache => Set<EksternNavneoppslagCacheEntitet>();
    public DbSet<BegrepsforekomstEntitet> Begrepsforekomster => Set<BegrepsforekomstEntitet>();
    public DbSet<BegrepsrelasjonEntitet> Begrepsrelasjoner => Set<BegrepsrelasjonEntitet>();
    // [Ny, #212, 2026-09-10]
    public DbSet<BegrepDefinisjonRelasjonKandidatEntitet> BegrepDefinisjonRelasjonKandidater => Set<BegrepDefinisjonRelasjonKandidatEntitet>();
    public DbSet<BegrepDefinisjonRelasjonEntitet> BegrepDefinisjonRelasjoner => Set<BegrepDefinisjonRelasjonEntitet>();
    public DbSet<Bruker> Brukere => Set<Bruker>();
    public DbSet<BrukerVisningsinnstillingEntitet> BrukerVisningsinnstillinger => Set<BrukerVisningsinnstillingEntitet>();
    public DbSet<RettskildeEntitet> Rettskilder => Set<RettskildeEntitet>();
    public DbSet<RettskildeNodeEntitet> RettskildeNoder => Set<RettskildeNodeEntitet>();
    public DbSet<RettskildeReferanseEntitet> RettskildeReferanser => Set<RettskildeReferanseEntitet>();
    public DbSet<RettskildeHjemmelEntitet> RettskildeHjemler => Set<RettskildeHjemmelEntitet>();
    public DbSet<RettskildeEndringEntitet> RettskildeEndringer => Set<RettskildeEndringEntitet>();
    public DbSet<RettskildeDisposisjonstypeEntitet> RettskildeDisposisjonstyper => Set<RettskildeDisposisjonstypeEntitet>(); // [Ny, issue #395]
    public DbSet<TekstTaggEntitet> TekstTagger => Set<TekstTaggEntitet>();
    public DbSet<TaggKindKonfigurasjonEntitet> TaggKindKonfigurasjoner => Set<TaggKindKonfigurasjonEntitet>();
    public DbSet<HandbokKommentarMetadataEntitet> HandbokKommentarMetadata => Set<HandbokKommentarMetadataEntitet>();
    public DbSet<RettskildeNodeEmbeddingEntitet> RettskildeNodeEmbeddinger => Set<RettskildeNodeEmbeddingEntitet>();
    public DbSet<ProveniensEntitet> Proveniens => Set<ProveniensEntitet>();
    public DbSet<TjenesteEntitet> Tjenester => Set<TjenesteEntitet>();
    public DbSet<HandlingEntitet> Handlinger => Set<HandlingEntitet>();
    public DbSet<TjenesteRegelverksreferanseEntitet> TjenesteRegelverksreferanser => Set<TjenesteRegelverksreferanseEntitet>();
    public DbSet<TjenesteRegelverksreferanseForslagEntitet> TjenesteRegelverksreferanseForslag => Set<TjenesteRegelverksreferanseForslagEntitet>();
    public DbSet<HandlingRegelverksreferanseEntitet> HandlingRegelverksreferanser => Set<HandlingRegelverksreferanseEntitet>();
    public DbSet<HandlingRegelverksreferanseForslagEntitet> HandlingRegelverksreferanseForslag => Set<HandlingRegelverksreferanseForslagEntitet>();
    public DbSet<HandlingTjenesteEntitet> HandlingTjenester => Set<HandlingTjenesteEntitet>();
    public DbSet<HendelseEntitet> Hendelser => Set<HendelseEntitet>();
    public DbSet<TjenesteHendelseEntitet> TjenesteHendelser => Set<TjenesteHendelseEntitet>();
    public DbSet<TjenesteavhengighetEntitet> Tjenesteavhengigheter => Set<TjenesteavhengighetEntitet>();
    public DbSet<EksternTjenestereferanseEntitet> EksterneTjenestereferanser => Set<EksternTjenestereferanseEntitet>();
    // [FJERNET, issue #311] VirksomhetRelasjoner — R-kanter i Strukturkanter.
    public DbSet<RelasjonsTypeKonfigurasjonEntitet> RelasjonsTypeKonfigurasjoner => Set<RelasjonsTypeKonfigurasjonEntitet>();
    public DbSet<HandbokRettskildeomfangEntitet> HandbokRettskildeomfang => Set<HandbokRettskildeomfangEntitet>();
    public DbSet<KunnskapsbibliotekLenkeEntitet> KunnskapsbibliotekLenker => Set<KunnskapsbibliotekLenkeEntitet>();
    public DbSet<KunnskapsbibliotekFilEntitet> KunnskapsbibliotekFiler => Set<KunnskapsbibliotekFilEntitet>();
    public DbSet<LovdataKatalogOppforingEntitet> LovdataKatalogOppforinger => Set<LovdataKatalogOppforingEntitet>();
    public DbSet<LovdataImportstatusEntitet> LovdataImportstatuser => Set<LovdataImportstatusEntitet>();
    public DbSet<LovdataImportstatusHistorikkEntitet> LovdataImportstatusHistorikk => Set<LovdataImportstatusHistorikkEntitet>();
    public DbSet<LovdataResynkKjoringEntitet> LovdataResynkKjoringer => Set<LovdataResynkKjoringEntitet>();
    public DbSet<LovdataResynkInnstillingEntitet> LovdataResynkInnstillinger => Set<LovdataResynkInnstillingEntitet>();
    public DbSet<EksternKildeEntitet> EksterneKilder => Set<EksternKildeEntitet>();
    // [Ny, issue #249, 2026-09-10] Varig register over feil funnet i selve KILDEN — se KildefeilEntitet.
    public DbSet<KildefeilEntitet> Kildefeil => Set<KildefeilEntitet>();
    // [Ny, issue #429] Funn til vurdering — se Funn og FunnEntitet.
    public DbSet<FunnEntitet> Funn => Set<FunnEntitet>();
    public DbSet<FunnKoblingEntitet> FunnKoblinger => Set<FunnKoblingEntitet>();
    public DbSet<FunnVurderingspunktEntitet> FunnVurderingspunkter => Set<FunnVurderingspunktEntitet>();
    // [Ny, issue #472 PR 1] Statusen per hjemmelsrad, avledet av maskinregelen — se Hjemmelsstatus og HjemmelsstatusEntitet.
    public DbSet<HjemmelsstatusEntitet> Hjemmelsstatuser => Set<HjemmelsstatusEntitet>();
    public DbSet<NettsideStiEntitet> NettsideStier => Set<NettsideStiEntitet>();
    public DbSet<NettsideLenkeEntitet> NettsideLenker => Set<NettsideLenkeEntitet>();
    public DbSet<BegrepEntitet> Begreper => Set<BegrepEntitet>();
    public DbSet<KodelisteEntitet> Kodelister => Set<KodelisteEntitet>();
    public DbSet<KodelisteKodeEntitet> KodelisteKoder => Set<KodelisteKodeEntitet>();
    public DbSet<TjenestePremissEntitet> TjenestePremisser => Set<TjenestePremissEntitet>();
    public DbSet<HandlingMasterforslagEntitet> HandlingMasterforslag => Set<HandlingMasterforslagEntitet>();
    public DbSet<SkjemakoblingEntitet> Skjemakoblinger => Set<SkjemakoblingEntitet>(); // [Ny, oppdraget 2026-12-23, docs/40]
    public DbSet<HandlingKildereferanseEntitet> HandlingKildereferanser => Set<HandlingKildereferanseEntitet>(); // [Ny, kilde 4, docs/40 §10]
    public DbSet<TjenesteAvvikEntitet> TjenesteAvvik => Set<TjenesteAvvikEntitet>(); // [Ny, kommunale mastertjenester, docs/41 §3]
    public DbSet<DatasettEntitet> Datasett => Set<DatasettEntitet>();
    public DbSet<DatasettVerdiEntitet> DatasettVerdier => Set<DatasettVerdiEntitet>();
    public DbSet<VilkarEntitet> Vilkar => Set<VilkarEntitet>();
    public DbSet<VilkarInputDatasettEntitet> VilkarInputDatasett => Set<VilkarInputDatasettEntitet>();
    public DbSet<RegelnodeEntitet> Regelnoder => Set<RegelnodeEntitet>();
    public DbSet<RegelnodeBarnEntitet> RegelnodeBarn => Set<RegelnodeBarnEntitet>();
    public DbSet<UnntakEntitet> Unntak => Set<UnntakEntitet>();
    public DbSet<VilkarstreKommentarEntitet> VilkarstreKommentarer => Set<VilkarstreKommentarEntitet>();

    /// <summary>
    /// UTC-ticks-konverteringen gjelder alle <see cref="DateTimeOffset"/>-felter, og settes ett sted
    /// framfor på 18 properties. Kun på SQLite — Postgres har <c>timestamptz</c> og trenger den ikke.
    /// </summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder b)
    {
        if (Database.IsSqlite())
        {
            b.Properties<DateTimeOffset>().HaveConversion<UtcTicksKonverter>();
        }
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        // EF cacher modellen per provider, så det er trygt å forgrene på motor her.
        var sqlite = Database.IsSqlite();
        var jsonKolonne = sqlite ? "TEXT" : "jsonb";

        b.Entity<Virksomhet>(e =>
        {
            // [ENDRET, issue #310] CHECK for Aktortype — samme lukkede-vokabular-mønster som
            // ck_begreper_navneformgrunn. NULL (uavklart) er BEVISST gyldig, se Virksomhet.Aktortype.
            // [ENDRET, issue #353] + 'ordning' (ikke-aktør som rettskilden gir en funksjon, Nodetyper.Ordning) og
            // ordningstypen, som bare finnes på en ordning (CHECK ck_virksomheter_ordningstype). NULL = ikke angitt.
            e.ToTable("virksomheter", t =>
            {
                t.HasCheckConstraint(
                    "ck_virksomheter_aktortype",
                    "aktortype IS NULL OR aktortype IN ('rettssubjekt', 'organ', 'organisatorisk_enhet', 'ordning')");
                t.HasCheckConstraint(
                    "ck_virksomheter_ordningstype",
                    "ordningstype IS NULL OR (aktortype = 'ordning' AND ordningstype IN ('trygdeordning', 'fond', 'tilskuddsordning'))");
            });
            e.HasKey(x => x.Id).HasName("virksomheter_pkey");
            e.Property(x => x.Aktortype).HasColumnName("aktortype");
            e.Property(x => x.Ordningstype).HasColumnName("ordningstype");
            e.Property(x => x.Navn).HasColumnName("navn");
            e.Property(x => x.Organisasjonsnummer).HasColumnName("organisasjonsnummer");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.Kommunenummer).HasColumnName("kommunenummer");
            e.Property(x => x.Forvaltningsniva).HasColumnName("forvaltningsniva");
            e.Property(x => x.OrganisasjonsformKode).HasColumnName("organisasjonsform_kode");
            e.Property(x => x.Sektorkode).HasColumnName("sektorkode");
            e.Property(x => x.OverordnetEnhetId).HasColumnName("overordnet_enhet_id");
            e.Property(x => x.SistBrregSynkronisert).HasColumnName("sist_brreg_synkronisert");
            e.Property(x => x.Aktiv).HasColumnName("aktiv").HasDefaultValue(true);
            // [Ny, issue #395, M5] Nedlagte aktører. Se Virksomhet.Livsstatus.
            e.Property(x => x.Livsstatus).HasColumnName("livsstatus");
            e.Property(x => x.GyldigFra).HasColumnName("gyldig_fra");
            e.Property(x => x.GyldigTil).HasColumnName("gyldig_til");
            // [Ny, issue #397] Duplikat erstattet av en annen aktør (reversibelt).
            e.Property(x => x.ErstattetAvId).HasColumnName("erstattet_av_id");
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.ErstattetAvId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable("virksomheter", t => t.HasCheckConstraint("ck_virksomheter_livsstatus", "livsstatus IS NULL OR livsstatus = 'nedlagt'"));
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.OverordnetEnhetId);
            // [Ny, KI-aktørsveipet, prosjekteierens avgjørelse 2026-12-07] Godkjenningen av aktøren (samme ordliste som strukturkantene) og hvor
            // den kom fra. Se Virksomhet.Godkjenning.
            e.Property(x => x.Godkjenning).HasColumnName("godkjenning").HasDefaultValue(RegelIde.Data.Strukturkanter.Godkjent);
            e.Property(x => x.OppdagelsesKilde).HasColumnName("oppdagelses_kilde");
            e.ToTable("virksomheter", t => t.HasCheckConstraint("ck_virksomheter_godkjenning",
                "godkjenning IN ('maskinelt_foreslatt', 'manuelt_foreslatt', 'faglig_vurdert', 'godkjent', 'avvist')"));
            e.HasIndex(x => x.Organisasjonsnummer).IsUnique().HasDatabaseName("ux_virksomheter_organisasjonsnummer")
                .HasFilter("organisasjonsnummer IS NOT NULL");
        });

        b.Entity<VirksomhetNettsideEntitet>(e =>
        {
            e.ToTable("virksomhet_nettsider", t => t.HasCheckConstraint(
                "ck_virksomhet_nettsider_type", "type IN ('Hovedside', 'Ovrig')"));
            e.HasKey(x => x.Id).HasName("virksomhet_nettsider_pkey");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.Url).HasColumnName("url");
            e.Property(x => x.Type).HasColumnName("type");
            e.Property(x => x.Merknad).HasColumnName("merknad");
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.VirksomhetId).HasDatabaseName("ix_virksomhet_nettsider_virksomhet");
        });

        // [Ny, prosjekteierens avgjørelse 2026-12-08] Aktør → enhet i Forvaltningsdatabasen som ekstern dokumentasjon (aldri hjemmel,
        // CLAUDE.md §24). Én enhet kobles til høyst én aktør; en aktør kan ha flere enheter (etaten og hovedkontoret).
        b.Entity<VirksomhetEksternReferanseEntitet>(e =>
        {
            e.ToTable("virksomhet_eksterne_referanser", t =>
            {
                t.HasCheckConstraint("ck_virksomhet_eksterne_referanser_kilde", "kilde IN ('forvaltningsdatabasen')");
                t.HasCheckConstraint("ck_virksomhet_eksterne_referanser_koblingsregel", "koblingsregel IN ('orgnr', 'navn', 'ny')");
                t.HasCheckConstraint("ck_virksomhet_eksterne_referanser_godkjenning",
                    "godkjenning IN ('maskinelt_foreslatt', 'manuelt_foreslatt', 'faglig_vurdert', 'godkjent', 'avvist')");
            });
            e.HasKey(x => x.Id).HasName("virksomhet_eksterne_referanser_pkey");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.Kilde).HasColumnName("kilde");
            e.Property(x => x.EksternId).HasColumnName("ekstern_id");
            e.Property(x => x.EksterntNavn).HasColumnName("eksternt_navn");
            e.Property(x => x.Lenke).HasColumnName("lenke");
            e.Property(x => x.Koblingsregel).HasColumnName("koblingsregel");
            e.Property(x => x.Sitering).HasColumnName("sitering");
            e.Property(x => x.Godkjenning).HasColumnName("godkjenning");
            e.Property(x => x.OppdagelsesKilde).HasColumnName("oppdagelses_kilde");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt");
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.Kilde, x.EksternId }).IsUnique().HasDatabaseName("ux_virksomhet_eksterne_referanser_kilde_id");
            e.HasIndex(x => x.VirksomhetId).HasDatabaseName("ix_virksomhet_eksterne_referanser_virksomhet");
        });

        // [FJERNET, issue #311 «Strukturmodell 6», 2026-10-07] myndighetstildelinger og gruppe_medlemskap
        // (med ux_gruppe_medlemskap_par og ck_gruppe_medlemskap_ikke_selv) — droppet av migrasjonen
        // InnforStrukturkanttabell etter at radene er flyttet til strukturkanter. Se StrukturkantEntitet.
        //
        // [Ny, issue #311] strukturkanter — én tabell for R/K/M/O/A/G/I/T (docs/33 §4.3). Skrankene som KAN
        // uttrykkes uten oppslag står her (lukkede vokabular, nøyaktig én fra-node, høyst én til-node, ingen
        // selvkant, hjemmel ELLER kilde utenfor korpus); nodetype-reglene per kategori og sykelsjekken står i
        // StrukturkantTjeneste fordi de krever oppslag i begreper/andre kanter.
        //
        // INGEN unik indeks på «samme utsagn»: nøkkelen (kategori, type, fra, til, objekt, polaritet,
        // hjemmel, avgrensning) har fem nullbare ledd, og en unik indeks over dem ville enten sluppet
        // gjennom NULL-dubletter (Postgres' NULL-semantikk) eller krevd uttrykksindekser modellen ikke
        // sporer. Myndighetstildeling hadde heller ingen — en innført skranke kunne dessuten veltet
        // datamigreringen i et annet miljø. Idempotensen ligger i StrukturkantTjeneste.OpprettAsync.
        b.Entity<StrukturkantEntitet>(e =>
        {
            e.ToTable("strukturkanter", t =>
            {
                // [ENDRET, issue #353] + 'P' (plikt overfor motpart). [ENDRET, issue #368] + 'F' (oppgave/funksjon).
                t.HasCheckConstraint("ck_strukturkanter_kategori", "kategori IN ('R', 'K', 'P', 'F', 'M', 'O', 'A', 'G', 'I', 'T')");
                t.HasCheckConstraint("ck_strukturkanter_polaritet", "polaritet IN ('positiv', 'negativ')");
                // [ENDRET, issue #367 AC2] status er godkjenning (Strukturkanter.Statuser).
                t.HasCheckConstraint("ck_strukturkanter_status",
                    "status IN ('maskinelt_foreslatt', 'manuelt_foreslatt', 'faglig_vurdert', 'godkjent', 'avvist')");
                // [Ny, issue #313 / #374] En avvisning sier hvem (og når — settes sammen med sist_endret_av); begrunnelsen hører bare til en avvisning.
                t.HasCheckConstraint("ck_strukturkanter_avvist_hvem", "status <> 'avvist' OR (sist_endret_av IS NOT NULL AND sist_endret_tidspunkt IS NOT NULL)");
                t.HasCheckConstraint("ck_strukturkanter_avvisning_begrunnelse", "avvisning_begrunnelse IS NULL OR status = 'avvist'");
                // [Ny, issue #367 AC1/AC3] Kunnskapsstatus (Strukturkanter.Kunnskapsstatuser) med kravene til grunnlag (docs/profil/03 §5).
                // «avledet krever minst én premiss» går på tvers av tabeller og håndheves av constraint-triggeren
                // tr_strukturkanter_avledet_premiss (migrasjonen UtsagnsstatusOgDelegeringsadgang), ikke her.
                t.HasCheckConstraint("ck_strukturkanter_kunnskapsstatus",
                    "kunnskapsstatus IS NULL OR kunnskapsstatus IN ('tekstfunn', 'normalisering', 'fortolkning', 'avledet', "
                    + "'eksternt_dokumentert', 'uavklart', 'omstridt', 'foreldet')");
                t.HasCheckConstraint("ck_strukturkanter_kunnskapsstatus_grunnlag",
                    "(kunnskapsstatus IS NULL OR kunnskapsstatus <> 'eksternt_dokumentert' OR kilde_utenfor_korpus_tekst IS NOT NULL) "
                    + "AND (kunnskapsstatus IS NULL OR kunnskapsstatus NOT IN ('tekstfunn', 'normalisering') "
                    + "OR (hjemmel_rettskilde_id IS NOT NULL AND hjemmel_eid IS NOT NULL)) "
                    + "AND (kunnskapsstatus IS NULL OR kunnskapsstatus <> 'foreldet' OR entitetsstatus = 'foreldet')");
                t.HasCheckConstraint("ck_strukturkanter_entitetsstatus", "entitetsstatus IN ('gjeldende', 'foreldet')");
                if (!sqlite)
                {
                    t.HasCheckConstraint("ck_strukturkanter_tolkningsargumenter",
                        "tolkningsargumenter IS NULL OR tolkningsargumenter <@ ARRAY['ordlyd', 'kontekst_system', 'formal', 'forarbeider', "
                        + "'praksis', 'reelle_hensyn', 'antitetisk_analogisk']::text[]");
                    t.HasCheckConstraint("ck_strukturkanter_fortolkning",
                        "kunnskapsstatus IS NULL OR kunnskapsstatus <> 'fortolkning' "
                        + "OR (begrunnelse IS NOT NULL AND cardinality(tolkningsargumenter) > 0)");
                }
                // [Ny, issue #367 AC5 / #335] Delegeringsadgangen etter teksten, og slutningen etter alminnelige regler (bare når teksten
                // ikke regulerer det). Begge bare på K.
                t.HasCheckConstraint("ck_strukturkanter_delegeringsadgang",
                    "delegeringsadgang IS NULL OR (kategori = 'K' AND delegeringsadgang IN ('uttrykkelig_tillatt', 'uttrykkelig_forbudt', 'ikke_regulert'))");
                t.HasCheckConstraint("ck_strukturkanter_delegering_slutning",
                    "delegering_slutning IS NULL OR (kategori = 'K' AND delegeringsadgang = 'ikke_regulert' "
                    + "AND delegering_slutning IN ('trolig_delegerbar', 'trolig_ikke_delegerbar'))");
                t.HasCheckConstraint("ck_strukturkanter_fra_en",
                    "(fra_virksomhet_id IS NULL) <> (fra_begrep_id IS NULL)");
                t.HasCheckConstraint("ck_strukturkanter_til_hoyst_en",
                    "til_virksomhet_id IS NULL OR til_begrep_id IS NULL");
                // Bare K, P og T kan stå uten til-node (Strukturkanter.Noderegler.TilValgfri). [ENDRET, issue #353] + P:
                // betalingsmottakeren er null når teksten ikke sier hvem som får pengene.
                // [ENDRET, issue #368] + F: «skal samordne beredskapsarbeid» gjelder ikke en bestemt node.
                t.HasCheckConstraint("ck_strukturkanter_til_pakrevd",
                    "kategori IN ('K', 'P', 'F', 'T') OR til_virksomhet_id IS NOT NULL OR til_begrep_id IS NOT NULL");
                // [Ny, issue #368] En oppgave ER objektet (begrepsmanualen §F) — påkrevd på F.
                t.HasCheckConstraint("ck_strukturkanter_oppgave_objekt", "kategori <> 'F' OR objekt IS NOT NULL");
                // [ENDRET, issue #341] Unntak for selvregulering: normgivning der motparten er innehaveren selv
                // (Johanns beslutning P2 — «normgivning der B = A»). Alle andre selvkanter er fortsatt en feil.
                // [ENDRET, issue #353] Og for P mellom medlemmer av SAMME klasse/rolle («bør samiskopplæringen skje i samarbeid
                // mellom flere organ som omfattes av …», samisk opplæringsforskrift § 2): en distributiv plikt mellom
                // medlemmene, ikke en kant fra en aktør til seg selv. Bare på begrep-ender; en virksomhet har aldri plikt overfor
                // seg selv.
                t.HasCheckConstraint("ck_strukturkanter_ikke_selv",
                    "(kategori = 'K' AND typekode = 'normgivning') OR (kategori = 'P' AND fra_begrep_id IS NOT NULL) OR ("
                    + "(fra_virksomhet_id IS NULL OR til_virksomhet_id IS NULL OR fra_virksomhet_id <> til_virksomhet_id) "
                    + "AND (fra_begrep_id IS NULL OR til_begrep_id IS NULL OR fra_begrep_id <> til_begrep_id))");
                // [Ny, issue #341] Normform bare på K normgivning; grunnlag bare på K. NULL = ikke angitt. ([ENDRET, #367] delegerbar → delegeringsadgang.)
                t.HasCheckConstraint("ck_strukturkanter_normform",
                    "normform IS NULL OR (kategori = 'K' AND typekode = 'normgivning' "
                    + "AND normform IN ('forskrift', 'reglement', 'arbeidsordning', 'vedtekter', 'instruks'))");
                t.HasCheckConstraint("ck_strukturkanter_grunnlag",
                    "grunnlag IS NULL OR (kategori = 'K' AND grunnlag IN ('offentligrettslig', 'privatrettslig'))");
                // [Ny, issue #352] Undertype bare på K, og bare de undertypene typen har (Strukturkanter.Undertyper).
                // [ENDRET, issue #355] + oppnevning: utnevning, konstitusjon; avsetting: avsetting, oppsigelse, avskjed; vedtak: tilbakekall.
                t.HasCheckConstraint("ck_strukturkanter_undertype",
                    "undertype IS NULL OR (kategori = 'K' AND ("
                    + "(typekode = 'oppnevning' AND undertype IN ('valg', 'ansettelse', 'utpeking', 'oppnevning', 'utnevning', 'konstitusjon')) "
                    + "OR (typekode = 'avsetting' AND undertype IN ('avsetting', 'oppsigelse', 'avskjed')) "
                    + "OR (typekode = 'overproving' AND undertype IN ('anke')) "
                    + "OR (typekode = 'vedtak' AND undertype IN ('tilbakekall'))))");
                // [Ny, issue #353, jf. L14] Modalitet bare på P (skal/kan/bør). NULL = ikke angitt.
                // [ENDRET, issue #368] og på F (oppgave/funksjon): «skal» er plikten til å utføre oppgaven (Strukturkanter.KategorierMedModalitet).
                t.HasCheckConstraint("ck_strukturkanter_modalitet",
                    "modalitet IS NULL OR (kategori IN ('P', 'F') AND modalitet IN ('skal', 'kan', 'bor'))");
                // docs/33 §4.3: «HjemmelRettskildeId + HjemmelEid — påkrevd, ELLER KildeUtenforKorpus».
                // [ENDRET, Johanns beslutning 2026-10-07] ELLER i streng forstand: med hjemmel i korpus er alle
                // kilde-utenfor-feltene NULL; uten hjemmel er både teksten og TYPEN påkrevd.
                t.HasCheckConstraint("ck_strukturkanter_kilde",
                    "(hjemmel_rettskilde_id IS NOT NULL AND kilde_utenfor_korpus_tekst IS NULL "
                    + "AND kilde_utenfor_korpus_lenke IS NULL AND kilde_utenfor_korpus_type IS NULL "
                    + "AND kilde_utenfor_korpus_dokumentasjon IS NULL) "
                    + "OR (hjemmel_rettskilde_id IS NULL AND kilde_utenfor_korpus_tekst IS NOT NULL "
                    + "AND kilde_utenfor_korpus_type IS NOT NULL AND kilde_utenfor_korpus_dokumentasjon IS NOT NULL)");
                t.HasCheckConstraint("ck_strukturkanter_kilde_dokumentasjon",
                    "kilde_utenfor_korpus_dokumentasjon IS NULL OR kilde_utenfor_korpus_dokumentasjon IN ('primaer', 'sekundaer')");
                t.HasCheckConstraint("ck_strukturkanter_kilde_type",
                    "kilde_utenfor_korpus_type IS NULL OR kilde_utenfor_korpus_type IN "
                    + "('kgl_res', 'instruks', 'tildelingsbrev', 'vedtekter', 'styrevedtak', 'forarbeider', 'nettside_annet', 'register')");
                // [ENDRET, issue #312, 2026-10-08] 'register' lagt til — se Strukturkanter.Register.
            });
            e.HasKey(x => x.Id).HasName("strukturkanter_pkey");
            e.Property(x => x.Kategori).HasColumnName("kategori");
            e.Property(x => x.Typekode).HasColumnName("typekode");
            e.Property(x => x.FraVirksomhetId).HasColumnName("fra_virksomhet_id");
            e.Property(x => x.FraBegrepId).HasColumnName("fra_begrep_id");
            e.Property(x => x.TilVirksomhetId).HasColumnName("til_virksomhet_id");
            e.Property(x => x.TilBegrepId).HasColumnName("til_begrep_id");
            e.Property(x => x.Objekt).HasColumnName("objekt");
            e.Property(x => x.ObjektEli).HasColumnName("objekt_eli"); // [Ny, issue #395] ressortfordelingens lov
            e.Property(x => x.AvgrensningParagrafspennJson).HasColumnName("avgrensning_paragrafspenn_json").HasDefaultValue("[]");
            e.Property(x => x.AvgrensningTekst).HasColumnName("avgrensning_tekst");
            e.Property(x => x.Polaritet).HasColumnName("polaritet").HasDefaultValue("positiv");
            e.Property(x => x.HjemmelRettskildeId).HasColumnName("hjemmel_rettskilde_id");
            e.Property(x => x.HjemmelEid).HasColumnName("hjemmel_eid");
            e.Property(x => x.KildeUtenforKorpusTekst).HasColumnName("kilde_utenfor_korpus_tekst");
            e.Property(x => x.KildeUtenforKorpusLenke).HasColumnName("kilde_utenfor_korpus_lenke");
            e.Property(x => x.KildeUtenforKorpusLenker).HasColumnName("kilde_utenfor_korpus_lenker"); // [Ny, #385]
            e.Property(x => x.KildeUtenforKorpusType).HasColumnName("kilde_utenfor_korpus_type");
            e.Property(x => x.KildeUtenforKorpusDokumentasjon).HasColumnName("kilde_utenfor_korpus_dokumentasjon");
            e.Property(x => x.Normform).HasColumnName("normform");
            e.Property(x => x.Undertype).HasColumnName("undertype");
            e.Property(x => x.Modalitet).HasColumnName("modalitet");
            e.Property(x => x.Grunnlag).HasColumnName("grunnlag");
            e.Property(x => x.Delegeringsadgang).HasColumnName("delegeringsadgang");
            e.Property(x => x.DelegeringSlutning).HasColumnName("delegering_slutning");
            // [Ny, issue #367] Utsagnsstatus — se StrukturkantEntitet.
            e.Property(x => x.Kunnskapsstatus).HasColumnName("kunnskapsstatus");
            e.Property(x => x.Begrunnelse).HasColumnName("begrunnelse");
            e.Property(x => x.Tolkningsargumenter).HasColumnName("tolkningsargumenter");
            e.Property(x => x.Entitetsstatus).HasColumnName("entitetsstatus").HasDefaultValue("gjeldende");
            e.Property(x => x.ErstatterKantId).HasColumnName("erstatter_kant_id");
            e.Property(x => x.Profilversjon).HasColumnName("profilversjon");
            e.Property(x => x.HjemmelNodeId).HasColumnName("hjemmel_node_id");
            e.Property(x => x.HjemmelEndretTidspunkt).HasColumnName("hjemmel_endret_tidspunkt");
            e.Property(x => x.GyldigFra).HasColumnName("gyldig_fra");
            e.Property(x => x.GyldigTil).HasColumnName("gyldig_til");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("godkjent");
            e.Property(x => x.OppdagelsesKilde).HasColumnName("oppdagelses_kilde").HasDefaultValue("manuell");
            e.Property(x => x.Kommentar).HasColumnName("kommentar");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.SistEndretAv).HasColumnName("sist_endret_av");
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");
            e.Property(x => x.AvvisningBegrunnelse).HasColumnName("avvisning_begrunnelse"); // [Ny, issue #313 / #374]

            // CASCADE i alle ender: en kant uten en av sine noder er ingen opplysning. (VirksomhetRelasjon
            // hadde RESTRICT på til-siden, og VirksomhetSlettTjeneste slettet de radene eksplisitt før
            // virksomheten — samme effekt, nå uten særbehandling.) Hjemmelen: CASCADE som for
            // myndighetstildeling/gruppemedlemskap før #311 (en kant uten sin hjemmel ville brutt
            // ck_strukturkanter_kilde der det ikke finnes kilde utenfor korpus).
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.FraVirksomhetId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.TilVirksomhetId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<BegrepEntitet>().WithMany().HasForeignKey(x => x.FraBegrepId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<BegrepEntitet>().WithMany().HasForeignKey(x => x.TilBegrepId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.HjemmelRettskildeId).OnDelete(DeleteBehavior.Cascade);
            // [Ny, issue #367] Den versjonerte hjemmelnoden: SET NULL — noden forsvinner bare når rettskilden slettes, og da går kanten
            // uansett (CASCADE over). Revisjonskjeden: SET NULL, så en slettet rad ikke tar etterfølgeren med seg.
            e.HasOne<RettskildeNodeEntitet>().WithMany().HasForeignKey(x => x.HjemmelNodeId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<StrukturkantEntitet>().WithMany().HasForeignKey(x => x.ErstatterKantId).OnDelete(DeleteBehavior.SetNull);

            e.HasIndex(x => x.FraVirksomhetId).HasDatabaseName("ix_strukturkanter_fra_virksomhet");
            e.HasIndex(x => x.FraBegrepId).HasDatabaseName("ix_strukturkanter_fra_begrep");
            e.HasIndex(x => x.TilVirksomhetId).HasDatabaseName("ix_strukturkanter_til_virksomhet");
            e.HasIndex(x => x.TilBegrepId).HasDatabaseName("ix_strukturkanter_til_begrep");
            e.HasIndex(x => x.HjemmelRettskildeId).HasDatabaseName("ix_strukturkanter_hjemmel");
            e.HasIndex(x => new { x.Kategori, x.Typekode }).HasDatabaseName("ix_strukturkanter_kategori_type");
            e.HasIndex(x => x.Status).HasDatabaseName("ix_strukturkanter_status");
            e.HasIndex(x => x.KildeUtenforKorpusType).HasDatabaseName("ix_strukturkanter_kilde_type");
            e.HasIndex(x => x.HjemmelNodeId).HasDatabaseName("ix_strukturkanter_hjemmel_node");
            e.HasIndex(x => x.ErstatterKantId).HasDatabaseName("ix_strukturkanter_erstatter");
            // [Ny, issue #367 AC3] Foreldede analyser (revidert, ikke slettet) er historikk: alle oppslag ser bare de gjeldende. Historikken
            // leses med IgnoreQueryFilters().
            // [ENDRET, issue #313 / #374] Og avviste forslag er historikk på samme måte: de slettes ikke, men vises ikke i aktør- og
            // rettskildevisningen eller i S-oppslagene. «Vis avviste» og forslagslasterens «tidligere avvist»-sjekk leser dem med
            // IgnoreQueryFilters() + entitetsstatus = gjeldende (StrukturkantTjeneste.GjeldendeInklAvviste).
            e.HasQueryFilter(x => x.Entitetsstatus == "gjeldende" && x.Status != "avvist");
        });

        // [Ny, issue #385 «aktøridentitet»] Aktørtypen som modellutsagn. Samme skranker som navneform_bindinger der de gjelder: lukkede
        // vokabular, hjemmel ELLER kilde utenfor korpus ELLER «hjemmel mangler» (bare som uavklart), kunnskapsstatus med grunnlag, godkjenning
        // med hvem som avviste. Virksomheter.aktortype er den godkjente verdien (AktoridentitetTjeneste.GodkjennAktortypeAsync).
        b.Entity<AktortypeUtsagnEntitet>(e =>
        {
            e.ToTable("aktortype_utsagn", t =>
            {
                t.HasCheckConstraint("ck_aktortype_utsagn_aktortype",
                    "aktortype IN ('rettssubjekt', 'organ', 'organisatorisk_enhet', 'ordning')");
                t.HasCheckConstraint("ck_aktortype_utsagn_ordningstype",
                    "ordningstype IS NULL OR (aktortype = 'ordning' AND ordningstype IN ('trygdeordning', 'fond', 'tilskuddsordning'))");
                t.HasCheckConstraint("ck_aktortype_utsagn_status",
                    "status IN ('maskinelt_foreslatt', 'manuelt_foreslatt', 'faglig_vurdert', 'godkjent', 'avvist')");
                t.HasCheckConstraint("ck_aktortype_utsagn_avvist_hvem",
                    "status <> 'avvist' OR (sist_endret_av IS NOT NULL AND sist_endret_tidspunkt IS NOT NULL)");
                t.HasCheckConstraint("ck_aktortype_utsagn_avvisning_begrunnelse", "avvisning_begrunnelse IS NULL OR status = 'avvist'");
                t.HasCheckConstraint("ck_aktortype_utsagn_kunnskapsstatus",
                    "kunnskapsstatus IS NULL "
                    + "OR (kunnskapsstatus IN ('tekstfunn', 'normalisering') AND hjemmel_rettskilde_id IS NOT NULL AND hjemmel_eid IS NOT NULL) "
                    + "OR (kunnskapsstatus = 'eksternt_dokumentert' AND kilde_utenfor_korpus_tekst IS NOT NULL) "
                    + (sqlite ? "OR (kunnskapsstatus = 'fortolkning' AND begrunnelse IS NOT NULL) "
                              : "OR (kunnskapsstatus = 'fortolkning' AND begrunnelse IS NOT NULL AND cardinality(tolkningsargumenter) > 0) ")
                    + "OR kunnskapsstatus IN ('uavklart', 'omstridt')");
                t.HasCheckConstraint("ck_aktortype_utsagn_kilde",
                    "(hjemmel_rettskilde_id IS NOT NULL AND hjemmel_eid IS NOT NULL AND kilde_utenfor_korpus_tekst IS NULL "
                    + "AND kilde_utenfor_korpus_type IS NULL AND kilde_utenfor_korpus_dokumentasjon IS NULL) "
                    + "OR (hjemmel_rettskilde_id IS NULL AND hjemmel_eid IS NULL AND kilde_utenfor_korpus_tekst IS NOT NULL "
                    + "AND kilde_utenfor_korpus_type IN ('kgl_res', 'instruks', 'tildelingsbrev', 'vedtekter', 'styrevedtak', 'forarbeider', "
                    + "'nettside_annet', 'register') AND kilde_utenfor_korpus_dokumentasjon IN ('primaer', 'sekundaer')) "
                    + "OR (hjemmel_rettskilde_id IS NULL AND hjemmel_eid IS NULL AND kilde_utenfor_korpus_tekst IS NULL "
                    + "AND kilde_utenfor_korpus_type IS NULL AND kilde_utenfor_korpus_dokumentasjon IS NULL "
                    + "AND (kunnskapsstatus IS NULL OR (kunnskapsstatus = 'uavklart' AND begrunnelse IS NOT NULL)))");
                if (!sqlite)
                {
                    t.HasCheckConstraint("ck_aktortype_utsagn_tolkningsargumenter",
                        "tolkningsargumenter IS NULL OR tolkningsargumenter <@ ARRAY['ordlyd', 'kontekst_system', 'formal', 'forarbeider', "
                        + "'praksis', 'reelle_hensyn', 'antitetisk_analogisk']::text[]");
                }
            });
            e.HasKey(x => x.Id).HasName("aktortype_utsagn_pkey");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.Aktortype).HasColumnName("aktortype");
            e.Property(x => x.Ordningstype).HasColumnName("ordningstype");
            e.Property(x => x.HjemmelRettskildeId).HasColumnName("hjemmel_rettskilde_id");
            e.Property(x => x.HjemmelEid).HasColumnName("hjemmel_eid");
            e.Property(x => x.KildeUtenforKorpusTekst).HasColumnName("kilde_utenfor_korpus_tekst");
            e.Property(x => x.KildeUtenforKorpusType).HasColumnName("kilde_utenfor_korpus_type");
            e.Property(x => x.KildeUtenforKorpusDokumentasjon).HasColumnName("kilde_utenfor_korpus_dokumentasjon");
            e.Property(x => x.KildeUtenforKorpusLenker).HasColumnName("kilde_utenfor_korpus_lenker");
            e.Property(x => x.Kunnskapsstatus).HasColumnName("kunnskapsstatus");
            e.Property(x => x.Begrunnelse).HasColumnName("begrunnelse");
            e.Property(x => x.Tolkningsargumenter).HasColumnName("tolkningsargumenter");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("manuelt_foreslatt");
            e.Property(x => x.OppdagelsesKilde).HasColumnName("oppdagelses_kilde").HasDefaultValue("manuell");
            e.Property(x => x.AvvisningBegrunnelse).HasColumnName("avvisning_begrunnelse");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.SistEndretAv).HasColumnName("sist_endret_av");
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.HjemmelRettskildeId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.VirksomhetId).HasDatabaseName("ix_aktortype_utsagn_virksomhet");
            e.HasIndex(x => x.HjemmelRettskildeId).HasDatabaseName("ix_aktortype_utsagn_hjemmel");
        });

        // [Ny, issue #378 B5] Bindingen av en generisk navneform per rettskilde. Samme skranker som strukturkanter etter #367 der de
        // gjelder: lukkede vokabular, hjemmel ELLER kilde utenfor korpus (strengt), kunnskapsstatus med grunnlag, godkjenning med hvem
        // som avviste. Referenten er nøyaktig én av virksomhet og begrep. To gjeldende, ikke avviste bindinger med samme virkeområde (navneform,
        // rettskilde, paragrafspenn) og OVERLAPPENDE gyldighet er en motsigelse; det avvises i GeneriskNavneformTjeneste.OpprettBindingAsync.
        // [ENDRET, issue #378, Johanns beslutning 2026-10-16] Ikke lenger en unik indeks: med gyldig fra/til kan samme virkeområde ha to
        // bindinger etter hverandre i tid (ressortendring), og overlapp kan ikke uttrykkes som en unik indeks over nullbare datoer.
        b.Entity<NavneformBindingEntitet>(e =>
        {
            e.ToTable("navneform_bindinger", t =>
            {
                // [ENDRET, issue #486] En forekomstbinding med en lesning uten referent (fremmed stat, ikke aktør, funksjon, slutning …) har ingen
                // referent. Alle andre har nøyaktig én, som før.
                t.HasCheckConstraint("ck_navneform_bindinger_referent_en",
                    "((til_virksomhet_id IS NULL) <> (til_begrep_id IS NULL)) OR (til_virksomhet_id IS NULL AND til_begrep_id IS NULL "
                    + "AND tekst_tagg_id IS NOT NULL AND lesning IN ('fremmed_stat', 'generisk_konvensjonsstat', 'ikke_aktor', 'funksjon', 'slutning'))");
                // [Ny, issue #486] Lesningen er en lukket liste og står bare på en forekomstbinding. En slutning er alltid et forslag (eller avvist):
                // den har ingen referent og kan ikke godkjennes som den er.
                // [ENDRET, Refs #486 PR 2] + kongen_i_statsrad og statsradet (tagg per forekomst av «statsråd»). Begge har referent.
                t.HasCheckConstraint("ck_navneform_bindinger_lesning",
                    "lesning IS NULL OR (tekst_tagg_id IS NOT NULL AND lesning IN ('fremmed_stat', 'generisk_konvensjonsstat', 'ikke_aktor', "
                    + "'rolle_statsrad', 'funksjon', 'regjeringens_resolusjon', 'slutning', 'kongen_i_statsrad', 'statsradet'))");
                t.HasCheckConstraint("ck_navneform_bindinger_slutning_forslag",
                    "lesning IS NULL OR lesning <> 'slutning' OR status IN ('maskinelt_foreslatt', 'manuelt_foreslatt', 'avvist')");
                t.HasCheckConstraint("ck_navneform_bindinger_forekomst_spenn", "tekst_tagg_id IS NULL OR paragrafspenn_json = '[]'");
                // [Ny, issue #378, Johanns beslutning 2026-10-16] Bindingens egen gyldighet.
                t.HasCheckConstraint("ck_navneform_bindinger_gyldighet", "gyldig_fra IS NULL OR gyldig_til IS NULL OR gyldig_fra <= gyldig_til");
                t.HasCheckConstraint("ck_navneform_bindinger_status",
                    "status IN ('maskinelt_foreslatt', 'manuelt_foreslatt', 'faglig_vurdert', 'godkjent', 'avvist')");
                t.HasCheckConstraint("ck_navneform_bindinger_avvist_hvem",
                    "status <> 'avvist' OR (sist_endret_av IS NOT NULL AND sist_endret_tidspunkt IS NOT NULL)");
                t.HasCheckConstraint("ck_navneform_bindinger_avvisning_begrunnelse", "avvisning_begrunnelse IS NULL OR status = 'avvist'");
                t.HasCheckConstraint("ck_navneform_bindinger_entitetsstatus", "entitetsstatus IN ('gjeldende', 'foreldet')");
                t.HasCheckConstraint("ck_navneform_bindinger_kunnskapsstatus",
                    "kunnskapsstatus IS NULL OR kunnskapsstatus IN ('tekstfunn', 'normalisering', 'fortolkning', 'avledet', "
                    + "'eksternt_dokumentert', 'uavklart', 'omstridt', 'foreldet')");
                t.HasCheckConstraint("ck_navneform_bindinger_kunnskapsstatus_grunnlag",
                    "(kunnskapsstatus IS NULL OR kunnskapsstatus <> 'eksternt_dokumentert' OR kilde_utenfor_korpus_tekst IS NOT NULL) "
                    + "AND (kunnskapsstatus IS NULL OR kunnskapsstatus NOT IN ('tekstfunn', 'normalisering') "
                    + "OR (hjemmel_rettskilde_id IS NOT NULL AND hjemmel_eid IS NOT NULL)) "
                    + "AND (kunnskapsstatus IS NULL OR kunnskapsstatus <> 'foreldet' OR entitetsstatus = 'foreldet')");
                if (!sqlite)
                {
                    t.HasCheckConstraint("ck_navneform_bindinger_tolkningsargumenter",
                        "tolkningsargumenter IS NULL OR tolkningsargumenter <@ ARRAY['ordlyd', 'kontekst_system', 'formal', 'forarbeider', "
                        + "'praksis', 'reelle_hensyn', 'antitetisk_analogisk']::text[]");
                    t.HasCheckConstraint("ck_navneform_bindinger_fortolkning",
                        "kunnskapsstatus IS NULL OR kunnskapsstatus <> 'fortolkning' "
                        + "OR (begrunnelse IS NOT NULL AND cardinality(tolkningsargumenter) > 0)");
                }
                t.HasCheckConstraint("ck_navneform_bindinger_kilde",
                    "(hjemmel_rettskilde_id IS NOT NULL AND hjemmel_eid IS NOT NULL AND kilde_utenfor_korpus_tekst IS NULL "
                    + "AND kilde_utenfor_korpus_lenke IS NULL AND kilde_utenfor_korpus_type IS NULL "
                    + "AND kilde_utenfor_korpus_dokumentasjon IS NULL) "
                    + "OR (hjemmel_rettskilde_id IS NULL AND hjemmel_eid IS NULL AND kilde_utenfor_korpus_tekst IS NOT NULL "
                    + "AND kilde_utenfor_korpus_type IS NOT NULL AND kilde_utenfor_korpus_dokumentasjon IS NOT NULL) "
                    // [ENDRET, issue #385 AC8] «Hjemmel mangler»: ingen hjemmel og ingen kilde er lov bare som uavklart (docs/profil/03 §5:
                    // grunnlaget for uavklart er «hva som mangler», som står i begrunnelsen). Et synlig hull, ikke et tomt felt.
                    + "OR (hjemmel_rettskilde_id IS NULL AND hjemmel_eid IS NULL AND kilde_utenfor_korpus_tekst IS NULL "
                    + "AND kilde_utenfor_korpus_lenke IS NULL AND kilde_utenfor_korpus_type IS NULL "
                    + "AND kilde_utenfor_korpus_dokumentasjon IS NULL AND kunnskapsstatus = 'uavklart' AND begrunnelse IS NOT NULL)");
                t.HasCheckConstraint("ck_navneform_bindinger_kilde_dokumentasjon",
                    "kilde_utenfor_korpus_dokumentasjon IS NULL OR kilde_utenfor_korpus_dokumentasjon IN ('primaer', 'sekundaer')");
                t.HasCheckConstraint("ck_navneform_bindinger_kilde_type",
                    "kilde_utenfor_korpus_type IS NULL OR kilde_utenfor_korpus_type IN "
                    + "('kgl_res', 'instruks', 'tildelingsbrev', 'vedtekter', 'styrevedtak', 'forarbeider', 'nettside_annet', 'register')");
            });
            e.HasKey(x => x.Id).HasName("navneform_bindinger_pkey");
            e.Property(x => x.NavneformId).HasColumnName("navneform_id");
            e.Property(x => x.RettskildeId).HasColumnName("rettskilde_id");
            e.Property(x => x.ParagrafspennJson).HasColumnName("paragrafspenn_json").HasDefaultValue("[]");
            e.Property(x => x.TilVirksomhetId).HasColumnName("til_virksomhet_id");
            e.Property(x => x.TilBegrepId).HasColumnName("til_begrep_id");
            e.Property(x => x.HjemmelRettskildeId).HasColumnName("hjemmel_rettskilde_id");
            e.Property(x => x.HjemmelEid).HasColumnName("hjemmel_eid");
            e.Property(x => x.HjemmelNodeId).HasColumnName("hjemmel_node_id");
            e.Property(x => x.KildeUtenforKorpusTekst).HasColumnName("kilde_utenfor_korpus_tekst");
            e.Property(x => x.KildeUtenforKorpusLenke).HasColumnName("kilde_utenfor_korpus_lenke");
            e.Property(x => x.KildeUtenforKorpusLenker).HasColumnName("kilde_utenfor_korpus_lenker"); // [Ny, #385]
            e.Property(x => x.HjemmelEndretTidspunkt).HasColumnName("hjemmel_endret_tidspunkt"); // [Ny, #385 AC12]
            e.Property(x => x.KildeUtenforKorpusType).HasColumnName("kilde_utenfor_korpus_type");
            e.Property(x => x.KildeUtenforKorpusDokumentasjon).HasColumnName("kilde_utenfor_korpus_dokumentasjon");
            e.Property(x => x.Kunnskapsstatus).HasColumnName("kunnskapsstatus");
            e.Property(x => x.Begrunnelse).HasColumnName("begrunnelse");
            e.Property(x => x.Tolkningsargumenter).HasColumnName("tolkningsargumenter");
            e.Property(x => x.Profilversjon).HasColumnName("profilversjon");
            e.Property(x => x.GyldigFra).HasColumnName("gyldig_fra");
            e.Property(x => x.GyldigTil).HasColumnName("gyldig_til");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("manuelt_foreslatt");
            e.Property(x => x.Entitetsstatus).HasColumnName("entitetsstatus").HasDefaultValue("gjeldende");
            e.Property(x => x.ErstatterBindingId).HasColumnName("erstatter_binding_id");
            e.Property(x => x.OppdagelsesKilde).HasColumnName("oppdagelses_kilde").HasDefaultValue("manuell");
            e.Property(x => x.Kommentar).HasColumnName("kommentar");
            e.Property(x => x.AvvisningBegrunnelse).HasColumnName("avvisning_begrunnelse");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.SistEndretAv).HasColumnName("sist_endret_av");
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");
            e.Property(x => x.TekstTaggId).HasColumnName("tekst_tagg_id"); // [Ny, #486]
            e.Property(x => x.Lesning).HasColumnName("lesning"); // [Ny, #486]
            // [Ny, issue #486] Taggen er spennet for en forekomstbinding. CASCADE: uten taggen gjelder bindingen ingen forekomst.
            e.HasOne<TekstTaggEntitet>().WithMany().HasForeignKey(x => x.TekstTaggId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.TekstTaggId).HasDatabaseName("ix_navneform_bindinger_tekst_tagg");

            // CASCADE fra navneformen, rettskilden og referenten: en binding uten noen av dem er ingen opplysning (samme valg som
            // strukturkanter). Hjemmelen: CASCADE som strukturkanter (ellers ville ck_navneform_bindinger_kilde brytes).
            e.HasOne<BegrepEntitet>().WithMany().HasForeignKey(x => x.NavneformId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.RettskildeId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.TilVirksomhetId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<BegrepEntitet>().WithMany().HasForeignKey(x => x.TilBegrepId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.HjemmelRettskildeId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeNodeEntitet>().WithMany().HasForeignKey(x => x.HjemmelNodeId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<NavneformBindingEntitet>().WithMany().HasForeignKey(x => x.ErstatterBindingId).OnDelete(DeleteBehavior.SetNull);

            e.HasIndex(x => new { x.NavneformId, x.RettskildeId }, "ix_navneform_bindinger_navneform_rettskilde");
            e.HasIndex(x => x.RettskildeId).HasDatabaseName("ix_navneform_bindinger_rettskilde");
            e.HasIndex(x => x.TilVirksomhetId).HasDatabaseName("ix_navneform_bindinger_til_virksomhet");
            e.HasIndex(x => x.TilBegrepId).HasDatabaseName("ix_navneform_bindinger_til_begrep");
            e.HasIndex(x => x.HjemmelRettskildeId).HasDatabaseName("ix_navneform_bindinger_hjemmel");
            e.HasIndex(x => x.HjemmelNodeId).HasDatabaseName("ix_navneform_bindinger_hjemmel_node");
            e.HasIndex(x => x.ErstatterBindingId).HasDatabaseName("ix_navneform_bindinger_erstatter");
        });

        // [Ny, issue #367 AC3] Premissene for et avledet utsagn. CASCADE fra kanten; RESTRICT fra premisset — et premiss som slettes,
        // ville ellers stille fjerne grunnlaget for slutningen (en revisjon gjør det foreldet i stedet).
        b.Entity<StrukturkantPremissEntitet>(e =>
        {
            e.ToTable("strukturkant_premisser", t =>
                t.HasCheckConstraint("ck_strukturkant_premisser_ikke_selv", "kant_id <> premiss_kant_id"));
            e.HasKey(x => new { x.KantId, x.PremissKantId }).HasName("strukturkant_premisser_pkey");
            e.Property(x => x.KantId).HasColumnName("kant_id");
            e.Property(x => x.PremissKantId).HasColumnName("premiss_kant_id");
            e.HasOne<StrukturkantEntitet>().WithMany().HasForeignKey(x => x.KantId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<StrukturkantEntitet>().WithMany().HasForeignKey(x => x.PremissKantId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.PremissKantId).HasDatabaseName("ix_strukturkant_premisser_premiss");
        });

        b.Entity<StrukturkantBekreftelseEntitet>(e =>
        {
            e.ToTable("strukturkant_bekreftelser");
            e.HasKey(x => x.Id).HasName("strukturkant_bekreftelser_pkey");
            e.Property(x => x.Id).HasColumnName("Id");
            e.Property(x => x.KantId).HasColumnName("kant_id");
            e.Property(x => x.HjemmelRettskildeId).HasColumnName("hjemmel_rettskilde_id");
            e.Property(x => x.HjemmelEid).HasColumnName("hjemmel_eid");
            e.Property(x => x.Dato).HasColumnName("dato");
            e.Property(x => x.Kommentar).HasColumnName("kommentar");
            e.Property(x => x.OppdagelsesKilde).HasColumnName("oppdagelses_kilde");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").HasDefaultValueSql("now()");
            e.HasOne<StrukturkantEntitet>().WithMany().HasForeignKey(x => x.KantId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.HjemmelRettskildeId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.KantId, x.HjemmelRettskildeId, x.HjemmelEid }).IsUnique().HasDatabaseName("ux_strukturkant_bekreftelser");
        });

        b.Entity<VirksomhetKandidatEntitet>(e =>
        {
            e.ToTable("virksomhet_kandidater", t => t.HasCheckConstraint(
                "ck_virksomhet_kandidater_status", "status IN ('Venter', 'Godkjent', 'Avvist')"));
            e.HasKey(x => x.Id).HasName("virksomhet_kandidater_pkey");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.RettskildeId).HasColumnName("rettskilde_id");
            e.Property(x => x.NodeEid).HasColumnName("node_eid");
            e.Property(x => x.StartOffset).HasColumnName("start_offset");
            e.Property(x => x.EndOffset).HasColumnName("end_offset");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("Venter");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.BehandletAv).HasColumnName("behandlet_av");
            e.Property(x => x.BehandletTidspunkt).HasColumnName("behandlet_tidspunkt");
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.RettskildeId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.VirksomhetId).HasDatabaseName("ix_virksomhet_kandidater_virksomhet");
            e.HasIndex(x => x.RettskildeId).HasDatabaseName("ix_virksomhet_kandidater_rettskilde");
            // Sveipet skal ikke gjenskape en kandidat som allerede finnes for samme (virksomhet, node,
            // START-posisjon) — uansett status (docs/20 §2.6: "Venter"-status filtreres i APPLIKASJONEN
            // ved visning/ny sveip, men selve UNIKHETEN gjelder uansett status, ellers ville en Avvist-
            // rad ikke hindret gjenoppdukking som spesifisert). StartOffset er DEL AV NØKKELEN (ikke bare
            // node-nivå som opprinnelig skjematisert) — ett sveip kan gi flere uavhengige treff i samme
            // node (se VirksomhetKandidatEntitet.StartOffset-kommentaren), og disse må forbli distinkte
            // kandidater. To ulike navneformer kan ikke starte på samme tegn-posisjon i samme node, så
            // dette hindrer fortsatt reelle duplikater uten å kollapse ekte, uavhengige treff.
            e.HasIndex(x => new { x.VirksomhetId, x.RettskildeId, x.NodeEid, x.StartOffset }).IsUnique()
                .HasDatabaseName("ux_virksomhet_kandidater_virksomhet_node_start");
        });

        b.Entity<NavnekandidatEntitet>(e =>
        {
            e.ToTable("navnekandidater", t =>
            {
                t.HasCheckConstraint("ck_navnekandidater_status", "status IN ('Venter', 'Godkjent', 'Avvist')");
                // [ENDRET, issue #203 pkt. 2] 'administrativ_inndeling' lagt til — se BegrepEntitet.Begrepskategori.
                // [ENDRET, issue #310] 'klasse'/'rolle'/'omrade' lagt til, 'administrativ_inndeling' slått inn
                // i 'omrade'. 'gruppe' BLIR på en kandidat: = «nodetype ikke avgjort» (Nodetyper.Kandidatkategorier).
                t.HasCheckConstraint(
                    "ck_navnekandidater_kategori", "kategori IN ('virksomhet', 'gruppe', 'klasse', 'rolle', 'omrade')");
                // [Ny, konfidens-runden, 2026-09-09] Samme lukkede-vokabular-mønster som de to over.
                // NULL er gyldig: 'gruppe'-kandidater sendes aldri til SNL/SSR, og rader fra før
                // feltet fantes har ingen konfidens å oppgi. Se NavnekandidatEntitet.Konfidens.
                t.HasCheckConstraint("ck_navnekandidater_konfidens", "konfidens IS NULL OR konfidens IN ('hoy', 'lav')");
                t.HasCheckConstraint(
                    "ck_navnekandidater_konfidens_grunn",
                    "konfidens_grunn IS NULL OR konfidens_grunn IN "
                    + "('snl_treff', 'ssr_med_institusjonsord', 'ssr_uten_institusjonsord', 'ukjent_i_snl_og_ssr')");
            });
            e.HasKey(x => x.Id).HasName("navnekandidater_pkey");
            e.Property(x => x.ForeslattTekst).HasColumnName("foreslatt_tekst");
            e.Property(x => x.Kategori).HasColumnName("kategori");
            e.Property(x => x.RettskildeId).HasColumnName("rettskilde_id");
            e.Property(x => x.NodeEid).HasColumnName("node_eid");
            e.Property(x => x.StartOffset).HasColumnName("start_offset");
            e.Property(x => x.EndOffset).HasColumnName("end_offset");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("Venter");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.BehandletAv).HasColumnName("behandlet_av");
            e.Property(x => x.BehandletTidspunkt).HasColumnName("behandlet_tidspunkt");
            // [Ny, docs/31] Nullbar diskriminator — se NavnekandidatEntitet.OppdagelsesKilde sin kommentar.
            e.Property(x => x.OppdagelsesKilde).HasColumnName("oppdagelses_kilde");
            // [Ny, konfidens-runden, 2026-09-09] Se NavnekandidatEntitet.Konfidens/KonfidensGrunn.
            e.Property(x => x.Konfidens).HasColumnName("konfidens");
            e.Property(x => x.KonfidensGrunn).HasColumnName("konfidens_grunn");
            e.Property(x => x.AvvisningBegrunnelse).HasColumnName("avvisning_begrunnelse"); // [Ny, #385 AC7]
            e.Property(x => x.AktorkoGruppe).HasColumnName("aktorko_gruppe"); // [Ny, #440 PR 2] NULL = beregnet
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.RettskildeId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.RettskildeId).HasDatabaseName("ix_navnekandidater_rettskilde");
            // Samme idempotens-nøkkel-resonnement som ux_virksomhet_kandidater_virksomhet_node_start
            // (se den indeksens kommentar) — ETT sveip kan gi flere uavhengige treff i samme node, og
            // gjentatt sveip skal ikke gjenskape en kandidat som allerede finnes for nøyaktig denne
            // start-posisjonen, uansett status.
            e.HasIndex(x => new { x.RettskildeId, x.NodeEid, x.StartOffset }).IsUnique()
                .HasDatabaseName("ux_navnekandidater_rettskilde_node_start");
        });

        // [Ny, issue #203 pkt. 4] Korreksjonsregler — se NavnekandidatKorreksjonEntitet sin klassekommentar.
        b.Entity<NavnekandidatKorreksjonEntitet>(e =>
        {
            e.ToTable("navnekandidat_korreksjoner");
            e.HasKey(x => x.Id).HasName("navnekandidat_korreksjoner_pkey");
            e.Property(x => x.RettskildeId).HasColumnName("rettskilde_id");
            e.Property(x => x.OpprinneligTekst).HasColumnName("opprinnelig_tekst");
            e.Property(x => x.KorrigertTekst).HasColumnName("korrigert_tekst");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.SistEndretAv).HasColumnName("sist_endret_av");
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.RettskildeId).OnDelete(DeleteBehavior.Cascade);
            // Selve regelnøkkelen — se klassekommentaren for hvorfor paret, ikke bare teksten alene.
            e.HasIndex(x => new { x.RettskildeId, x.OpprinneligTekst }).IsUnique()
                .HasDatabaseName("ux_navnekandidat_korreksjoner_rettskilde_opprinnelig");
        });

        // [Ny, docs/31-navneform-berikelse-snl-ssr-spesifikasjon.md §3] Per-term cache for SNL/SSR-oppslag
        // — se EksternNavneoppslagCacheEntitet sin klassekommentar.
        b.Entity<EksternNavneoppslagCacheEntitet>(e =>
        {
            // [ENDRET, registernavn-runden, 2026-09-08] 'ssr-sted' lagt til som tredje kilde. Den er
            // et ANNET oppslag enn 'ssr': 'ssr' spør «finnes dette stedsnavnet?» (ja/nei-filter på en
            // TERM), mens 'ssr-sted' henter ALLE språkmerkede skrivemåter for ETT stedsobjekt, nøklet
            // på kommunenummer i stedet for på et navn. To ulike spørsmål mot samme API må ha to
            // cache-rader, ellers ville det ene svaret maskert det andre for samme nøkkel.
            e.ToTable("ekstern_navneoppslag_cache", t => t.HasCheckConstraint(
                "ck_ekstern_navneoppslag_cache_kilde", "kilde IN ('snl', 'ssr', 'ssr-sted')"));
            e.HasKey(x => x.Id).HasName("ekstern_navneoppslag_cache_pkey");
            e.Property(x => x.Term).HasColumnName("term");
            e.Property(x => x.Kilde).HasColumnName("kilde");
            e.Property(x => x.Treff).HasColumnName("treff");
            e.Property(x => x.TaksonomiKategori).HasColumnName("taksonomi_kategori");
            e.Property(x => x.AliasJson).HasColumnName("alias_json");
            e.Property(x => x.OrganisasjonsnummerFunnet).HasColumnName("organisasjonsnummer_funnet");
            e.Property(x => x.EksternUrl).HasColumnName("ekstern_url");
            e.Property(x => x.BekreftetNavn).HasColumnName("bekreftet_navn");
            e.Property(x => x.SkrivemateJson).HasColumnName("skrivemate_json");
            e.Property(x => x.SlaOppTidspunkt).HasColumnName("slaopp_tidspunkt").StandardNaa(sqlite);
            // Selve cache-nøkkelen — se klassekommentaren. Term er normalisert (små bokstaver) FØR
            // lagring, så denne indeksen kan være en vanlig (case-sensitiv) unik indeks.
            e.HasIndex(x => new { x.Term, x.Kilde }).IsUnique()
                .HasDatabaseName("ux_ekstern_navneoppslag_cache_term_kilde");
        });

        b.Entity<Bruker>(e =>
        {
            e.ToTable("brukere");
            e.HasKey(x => x.Id).HasName("brukere_pkey");
            e.Property(x => x.Navn).HasColumnName("navn");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.Rolle).HasColumnName("rolle");
            e.Property(x => x.AltinnBrukerId).HasColumnName("altinn_bruker_id");
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.VirksomhetId).HasDatabaseName("ix_brukere_virksomhet");
            // Partiell unik indeks: gjentatt innlogging skal treffe samme rad, men de seedede
            // testbrukerne har alle NULL her og må kunne eksistere side om side.
            e.HasIndex(x => x.AltinnBrukerId)
                .IsUnique()
                .HasFilter("altinn_bruker_id IS NOT NULL")
                .HasDatabaseName("ux_brukere_altinn_bruker_id");
        });

        b.Entity<BrukerVisningsinnstillingEntitet>(e =>
        {
            e.ToTable("bruker_visningsinnstillinger");
            e.HasKey(x => x.Id).HasName("bruker_visningsinnstillinger_pkey");
            e.Property(x => x.BrukerId).HasColumnName("bruker_id");
            e.Property(x => x.SeksjonsrekkefolgeJson).HasColumnName("seksjonsrekkefolge").HasColumnType(jsonKolonne).HasDefaultValue("[]");
            e.Property(x => x.SkjulteSeksjonerJson).HasColumnName("skjulte_seksjoner").HasColumnType(jsonKolonne).HasDefaultValue("[]");
            e.Property(x => x.AccordionRekkefolgeJson).HasColumnName("accordion_rekkefolge").HasColumnType(jsonKolonne).HasDefaultValue("[]");
            e.Property(x => x.AccordionApneJson).HasColumnName("accordion_apne").HasColumnType(jsonKolonne).HasDefaultValue("{}");

            e.HasOne<Bruker>().WithMany().HasForeignKey(x => x.BrukerId).OnDelete(DeleteBehavior.Cascade);
            // Én rad per bruker — se klassekommentaren.
            e.HasIndex(x => x.BrukerId).IsUnique().HasDatabaseName("ux_bruker_visningsinnstillinger_bruker");
        });

        b.Entity<RettskildeEntitet>(e =>
        {
            e.ToTable("rettskilder", t => t.HasCheckConstraint(
                "ck_rettskilder_importrolle", "importrolle IN ('primaer', 'referanse')"));
            e.ToTable("rettskilder", t => t.HasCheckConstraint(
                "ck_rettskilder_akn_xml", "importrolle = 'referanse' OR akn_xml IS NOT NULL"));
            e.HasKey(x => x.Id).HasName("rettskilder_pkey");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.Doctype).HasColumnName("doctype");
            e.Property(x => x.Kildetype).HasColumnName("kildetype");
            e.Property(x => x.Importrolle).HasColumnName("importrolle").HasDefaultValue("primaer");
            e.Property(x => x.Tittel).HasColumnName("tittel");
            e.Property(x => x.Kortnavn).HasColumnName("kortnavn");
            e.Property(x => x.Eli).HasColumnName("eli");
            e.Property(x => x.AknXml).HasColumnName("akn_xml");
            e.Property(x => x.Ikrafttredelse).HasColumnName("ikrafttredelse");
            e.Property(x => x.IkrafttredelseRaa).HasColumnName("ikrafttredelse_raa");
            e.Property(x => x.KonsolidertDato).HasColumnName("konsolidert_dato");
            e.Property(x => x.KonsolidertDatoRaa).HasColumnName("konsolidert_dato_raa");
            e.Property(x => x.SistEndretVed).HasColumnName("sist_endret_ved");
            e.Property(x => x.Utgiver).HasColumnName("utgiver");
            e.Property(x => x.AnsvarligDepartement).HasColumnName("ansvarlig_departement");
            // [Ny, 2026-09-03, issue #127] — se RettskildeEntitet sine likelydende felt.
            e.Property(x => x.Kunngjort).HasColumnName("kunngjort");
            e.Property(x => x.Rettsomrade).HasColumnName("rettsomrade");
            e.Property(x => x.EuEosHenvisning).HasColumnName("eu_eos_henvisning");
            e.Property(x => x.DokumentId).HasColumnName("dokument_id");
            e.Property(x => x.RefId).HasColumnName("ref_id");
            e.Property(x => x.GjelderFor).HasColumnName("gjelder_for");
            e.Property(x => x.Etat).HasColumnName("etat");
            e.Property(x => x.PublisertI).HasColumnName("publisert_i");
            e.Property(x => x.AnnetOmDokumentet).HasColumnName("annet_om_dokumentet");
            e.Property(x => x.SisteRettelse).HasColumnName("siste_rettelse");
            // [Ny, issue #395] konsolidert | kunngjort, NULL = ukjent. Se RettskildeEntitet.Kildeform.
            e.Property(x => x.Kildeform).HasColumnName("kildeform");
            e.Property(x => x.RentEndringsvedtak).HasColumnName("rent_endringsvedtak"); // [Ny, issue #395, avgjørelse 6]
            e.Property(x => x.RentEndringsvedtakGrunnlag).HasColumnName("rent_endringsvedtak_grunnlag");
            // [Ny, issue #446 PR 1] Vedtaksformen og ikraftstatusen. Se RettskildeEntitet.Vedtaksform og Vedtaksform.
            e.Property(x => x.Vedtaksform).HasColumnName("vedtaksform");
            e.Property(x => x.VedtaksformGrunnlag).HasColumnName("vedtaksform_grunnlag");
            e.Property(x => x.VedtaksformKunnskapsstatus).HasColumnName("vedtaksform_kunnskapsstatus");
            e.Property(x => x.VedtaksformRegelversjon).HasColumnName("vedtaksform_regelversjon");
            e.Property(x => x.IkraftStatus).HasColumnName("ikraft_status");
            e.Property(x => x.IkraftStatusGrunnlag).HasColumnName("ikraft_status_grunnlag");
            e.ToTable("rettskilder", t =>
            {
                t.HasCheckConstraint("ck_rettskilder_kildeform", "kildeform IS NULL OR kildeform IN ('konsolidert', 'kunngjort')");
                t.HasCheckConstraint("ck_rettskilder_vedtaksform", "vedtaksform IS NULL OR vedtaksform IN ('rent_endringsvedtak', "
                    + "'rent_ikrafttredelsesvedtak', 'rent_opphevingsvedtak', 'blandet', 'selvstendig', 'ukjent')");
                t.HasCheckConstraint("ck_rettskilder_ikraft_status", "ikraft_status IS NULL OR ikraft_status IN ('ja', 'delvis', 'ikke_i_kraft', 'utlopt', 'ukjent')");
            });
            // [Ny, fastsatt-av-runden, 2026-09-10, issue #215] Fastsetteren. Se entitetskommentaren
            // for hvorfor dette IKKE er virksomhet_id, og hvorfor etat-feltet ikke kan brukes.
            e.Property(x => x.FastsattAv).HasColumnName("fastsatt_av");
            e.Property(x => x.FastsattAvOrgannavn).HasColumnName("fastsatt_av_organnavn");
            e.Property(x => x.Status).HasColumnName("status");
            // Optimistic concurrency (05-arkitektur-og-nfk.md §2: "skal varsle og avvise en lagring
            // som ville overskrevet en endring gjort av en annen bruker") — konfigureres eksplisitt
            // som concurrency token, ikke bare et vanlig heltall. EF Core inkluderer da den GAMLE
            // versjon-verdien i WHERE-klausulen på UPDATE og kaster DbUpdateConcurrencyException
            // hvis en annen skriving allerede har økt den. Appen selv må øke Versjon ved hver
            // faktiske endring (kun rettskilder er versjonert, §2.1: dokumentnivå, ikke nodenivå).
            e.Property(x => x.Versjon).HasColumnName("versjon").HasDefaultValue(1).IsConcurrencyToken();
            e.Property(x => x.Entitetsstatus).HasColumnName("entitetsstatus").HasDefaultValue("gjeldende");
            e.Property(x => x.ErstatterId).HasColumnName("erstatter_id");
            e.Property(x => x.GyldigFra).HasColumnName("gyldig_fra");
            e.Property(x => x.GyldigTil).HasColumnName("gyldig_til");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.SistEndretAv).HasColumnName("sist_endret_av");
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");

            // Lag 1 (docs/15-handbok-dokumentgraf-notat.md §2/§8 Trinn 1) — hentet, bitidentisk original.
            e.Property(x => x.Url).HasColumnName("url");
            e.Property(x => x.Innhold).HasColumnName("innhold");
            e.Property(x => x.InnholdsHash).HasColumnName("innholds_hash");
            e.Property(x => x.Hentet).HasColumnName("hentet");
            e.Property(x => x.HttpEtag).HasColumnName("http_etag");
            e.Property(x => x.HttpLastModified).HasColumnName("http_last_modified");

            // RettsligStatus, to akser (§3.3, [LÅST] avklaringsrunde 1 2026-08-12).
            e.Property(x => x.NormativVirkning).HasColumnName("normativ_virkning");
            e.Property(x => x.FunksjonellRolle).HasColumnName("funksjonell_rolle");
            e.Property(x => x.InterntDokNr).HasColumnName("internt_dok_nr");
            e.Property(x => x.Revisjonsnr).HasColumnName("revisjonsnr");
            e.Property(x => x.VedtattAv).HasColumnName("vedtatt_av");
            e.Property(x => x.Vedtaksdato).HasColumnName("vedtaksdato");
            e.Property(x => x.Saksnummer).HasColumnName("saksnummer");
            e.Property(x => x.HjemmelEid).HasColumnName("hjemmel_eid");

            // Header-nivå irrelevant-markering (2026-08-30) — se RettskildeEntitet.ErIrrelevant.
            e.Property(x => x.ErIrrelevant).HasColumnName("er_irrelevant").HasDefaultValue(false);
            e.Property(x => x.IrrelevantKommentar).HasColumnName("irrelevant_kommentar");

            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.ErstatterId);
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId);

            // To partial unique-indekser i stedet for den opprinnelige ene (docs/00-endringslogg-v0.3.md):
            // 1) Delte/nasjonale kilder (virksomhet_id IS NULL) — kun én 'gjeldende' rad per ELI GLOBALT,
            //    slik at f.eks. alkoholloven aldri kan finnes som to forskjellige "gjeldende" rader.
            // 2) Virksomhetens egne lokale kilder (virksomhet_id IS NOT NULL) — kun én 'gjeldende' rad
            //    per ELI PER VIRKSOMHET. Uten dette skillet ville en global (eli)-constraint feilaktig
            //    hindret to ulike virksomheter fra hver å ha sin egen lokale forskrift med samme ELI-form.
            e.HasIndex(x => x.Eli).IsUnique()
                .HasDatabaseName("ux_rettskilder_eli_gjeldende_delt")
                .HasFilter("entitetsstatus = 'gjeldende' AND virksomhet_id IS NULL");
            e.HasIndex(x => new { x.VirksomhetId, x.Eli }).IsUnique()
                .HasDatabaseName("ux_rettskilder_eli_gjeldende_per_virksomhet")
                .HasFilter("entitetsstatus = 'gjeldende' AND virksomhet_id IS NOT NULL");
        });

        b.Entity<RettskildeNodeEntitet>(e =>
        {
            // [ENDRET, issue #446 PR 1] + CHECK for endringsrollen.
            e.ToTable("rettskilde_noder", t => t.HasCheckConstraint("ck_rettskilde_noder_endringsrolle",
                "endringsrolle IS NULL OR endringsrolle IN ('endringsinstruks', 'sitert_tekst', 'ikrafttredelse', 'oppheving')"));
            e.HasKey(x => x.Id).HasName("rettskilde_noder_pkey");
            e.Property(x => x.RettskildeId).HasColumnName("rettskilde_id");
            e.Property(x => x.Eid).HasColumnName("eid");
            e.Property(x => x.Kildesystem).HasColumnName("kildesystem").HasDefaultValue("lovdata");
            e.Property(x => x.KildeId).HasColumnName("kilde_id");
            e.Property(x => x.OffisiellEli).HasColumnName("offisiell_eli");
            e.Property(x => x.ParentNodeId).HasColumnName("parent_node_id");
            e.Property(x => x.NodeType).HasColumnName("node_type");
            e.Property(x => x.Nummer).HasColumnName("nummer");
            e.Property(x => x.Overskrift).HasColumnName("overskrift");
            e.Property(x => x.Tekst).HasColumnName("tekst");
            e.Property(x => x.TekstHash).HasColumnName("tekst_hash");
            e.Property(x => x.Opphevet).HasColumnName("opphevet").HasDefaultValue(false);
            e.Property(x => x.OpphevetDato).HasColumnName("opphevet_dato");
            // [Ny, issue #419] Merknad/veiledning i forskriftsteksten — se Merknadsnoder.
            e.Property(x => x.ErMerknad).HasColumnName("er_merknad").HasDefaultValue(false);
            // [Ny, issue #446 PR 1] Rollen i et endringsvedtak — se RettskildeNodeEntitet.Endringsrolle.
            e.Property(x => x.Endringsrolle).HasColumnName("endringsrolle");
            e.Property(x => x.Sorteringsrekkefolge).HasColumnName("sorteringsrekkefolge");
            e.Property(x => x.Versjon).HasColumnName("versjon").HasDefaultValue(1);
            e.Property(x => x.Entitetsstatus).HasColumnName("entitetsstatus").HasDefaultValue("gjeldende");
            e.Property(x => x.ErstatterNodeId).HasColumnName("erstatter_node_id");

            e.HasOne<RettskildeEntitet>().WithMany(r => r.Noder)
                .HasForeignKey(x => x.RettskildeId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeNodeEntitet>().WithMany()
                .HasForeignKey(x => x.ParentNodeId);
            e.HasOne<RettskildeNodeEntitet>().WithMany()
                .HasForeignKey(x => x.ErstatterNodeId);

            // Filtrert (ikke en vanlig UNIQUE) fra 2026-07-26 (docs/08-byggesteg1-teknisk-design.md §2,
            // ux_rettskilde_noder_eid_gjeldende): en redigert håndbok-seksjon oppretter en NY rad med
            // samme eid (§2.1) — den gamle raden får entitetsstatus='erstattet' i stedet for å bli
            // overskrevet, og må derfor kunne sameksistere med den nye uten å kollidere på
            // (rettskilde_id, eid). Virkningsløst for Lov/Forskrift-rader (alltid 'gjeldende').
            e.HasIndex(x => new { x.RettskildeId, x.Eid }).IsUnique()
                .HasDatabaseName("ux_rettskilde_noder_eid_gjeldende")
                .HasFilter("entitetsstatus = 'gjeldende'");
            e.HasIndex(x => x.ParentNodeId).HasDatabaseName("ix_rettskilde_noder_parent");
            e.HasIndex(x => new { x.Eid, x.TekstHash }).HasDatabaseName("ix_rettskilde_noder_eid_hash");
        });

        b.Entity<HandbokKommentarMetadataEntitet>(e =>
        {
            e.ToTable("handbok_kommentar_metadata");
            e.HasKey(x => x.NodeId).HasName("handbok_kommentar_metadata_pkey");
            e.Property(x => x.NodeId).HasColumnName("node_id").ValueGeneratedNever();
            e.Property(x => x.Dokumenttype).HasColumnName("dokumenttype");
            e.Property(x => x.Bindende).HasColumnName("bindende");
            e.Property(x => x.FesteNiva).HasColumnName("feste_niva");
            e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.Revisjonsgrunn).HasColumnName("revisjonsgrunn");
            e.Property(x => x.Publisert).HasColumnName("publisert");
            e.Property(x => x.SistFagligEndret).HasColumnName("sist_faglig_endret");
            e.Property(x => x.UnderoverskrifterJson).HasColumnName("underoverskrifter").HasColumnType(jsonKolonne).HasDefaultValue("[]");
            e.Property(x => x.Marginord).HasColumnName("marginord");
            e.Property(x => x.PraksisJson).HasColumnName("praksis").HasColumnType(jsonKolonne).HasDefaultValue("[]");

            // 1:1 med rettskilde_noder — samme Id, ingen egen surrogatnøkkel.
            e.HasOne<RettskildeNodeEntitet>().WithOne(n => n.HandbokMetadata)
                .HasForeignKey<HandbokKommentarMetadataEntitet>(x => x.NodeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<RettskildeNodeEmbeddingEntitet>(e =>
        {
            e.ToTable("rettskilde_node_embeddinger");
            e.HasKey(x => x.NodeId).HasName("rettskilde_node_embeddinger_pkey");
            e.Property(x => x.NodeId).HasColumnName("node_id").ValueGeneratedNever();
            e.Property(x => x.Embedding).HasColumnName("embedding");
            e.Property(x => x.Modell).HasColumnName("modell");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);

            // 1:1 med rettskilde_noder — ingen navigasjonsegenskap tilbake (i motsetning til
            // HandbokMetadata) siden dette kun konsumeres via RettskildeEmbeddingTjeneste/
            // RagKontekstHjelper, aldri via en Include fra RettskildeNodeEntitet selv.
            e.HasOne<RettskildeNodeEntitet>().WithMany()
                .HasForeignKey(x => x.NodeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<RettskildeReferanseEntitet>(e =>
        {
            e.ToTable("rettskilde_referanser");
            e.HasKey(x => x.Id).HasName("rettskilde_referanser_pkey");
            e.Property(x => x.FraNodeId).HasColumnName("fra_node_id");
            e.Property(x => x.TilRettskildeId).HasColumnName("til_rettskilde_id");
            e.Property(x => x.TilEid).HasColumnName("til_eid");
            e.Property(x => x.Opprinnelse).HasColumnName("opprinnelse").HasDefaultValue("import");
            e.Property(x => x.TekstStart).HasColumnName("tekst_start");
            e.Property(x => x.TekstLengde).HasColumnName("tekst_lengde");

            e.HasOne<RettskildeNodeEntitet>().WithMany()
                .HasForeignKey(x => x.FraNodeId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany()
                .HasForeignKey(x => x.TilRettskildeId);

            e.HasIndex(x => new { x.FraNodeId, x.TilRettskildeId, x.TilEid }).IsUnique()
                .HasDatabaseName("rettskilde_referanser_fra_node_id_til_rettskilde_id_til_ei_key");
        });

        b.Entity<RettskildeHjemmelEntitet>(e =>
        {
            e.ToTable("rettskilde_hjemler");
            e.HasKey(x => x.Id).HasName("rettskilde_hjemler_pkey");
            e.Property(x => x.RettskildeId).HasColumnName("rettskilde_id");
            e.Property(x => x.HjemmelEid).HasColumnName("hjemmel_eid");
            e.Property(x => x.HjemmelRettskildeId).HasColumnName("hjemmel_rettskilde_id");
            e.Property(x => x.Sorteringsrekkefolge).HasColumnName("sorteringsrekkefolge");
            // [Ny, hjemmel-presisjon-runden, 2026-09-10, issue #217] Se entitetskommentaren for hvorfor
            // en ULØST presisering lagres i stedet for å forsvinne.
            e.Property(x => x.UlostPresisering).HasColumnName("ulost_presisering");

            e.HasOne<RettskildeEntitet>().WithMany()
                .HasForeignKey(x => x.RettskildeId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany()
                .HasForeignKey(x => x.HjemmelRettskildeId);

            // Samme "unngå duplikatimport av samme referanse"-begrunnelse som
            // rettskilde_referanser_..._key over — en reimport av samme forskrift skriver til en NY
            // RettskildeId hver gang (§2.1), så denne hindrer kun duplikater INNENFOR én og samme import.
            e.HasIndex(x => new { x.RettskildeId, x.HjemmelEid }).IsUnique()
                .HasDatabaseName("ux_rettskilde_hjemler_rettskilde_id_hjemmel_eid");
            e.HasIndex(x => x.HjemmelRettskildeId).HasDatabaseName("ix_rettskilde_hjemler_hjemmel_rettskilde");
        });

        b.Entity<RettskildeEndringEntitet>(e =>
        {
            e.ToTable("rettskilde_endringer");
            e.HasKey(x => x.Id).HasName("rettskilde_endringer_pkey");
            e.Property(x => x.RettskildeId).HasColumnName("rettskilde_id");
            e.Property(x => x.EndringEid).HasColumnName("endring_eid");
            e.Property(x => x.EndringRettskildeId).HasColumnName("endring_rettskilde_id");
            e.Property(x => x.Sorteringsrekkefolge).HasColumnName("sorteringsrekkefolge");

            e.HasOne<RettskildeEntitet>().WithMany()
                .HasForeignKey(x => x.RettskildeId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany()
                .HasForeignKey(x => x.EndringRettskildeId);

            // Samme "unngå duplikatimport av samme referanse"-begrunnelse som
            // rettskilde_hjemler over — en reimport av samme rettskilde skriver til en NY
            // RettskildeId hver gang (§2.1), så denne hindrer kun duplikater INNENFOR én og samme import.
            e.HasIndex(x => new { x.RettskildeId, x.EndringEid }).IsUnique()
                .HasDatabaseName("ux_rettskilde_endringer_rettskilde_id_endring_eid");
            e.HasIndex(x => x.EndringRettskildeId).HasDatabaseName("ix_rettskilde_endringer_endring_rettskilde");
        });

        // [Ny, issue #395] Del 1 — disposisjonstyper. Se RettskildeDisposisjonstypeEntitet.
        b.Entity<RettskildeDisposisjonstypeEntitet>(e =>
        {
            e.ToTable("rettskilde_disposisjonstyper", t =>
            {
                t.HasCheckConstraint("ck_rettskilde_disposisjonstyper_type",
                    "disposisjonstype IN ('oppretting', 'navneendring', 'nedleggelse', 'omorganisering', 'overforing_ressortfordeling', "
                    + "'delegering', 'instruks', 'ikrafttredelse', 'regulering')");
                t.HasCheckConstraint("ck_rettskilde_disposisjonstyper_kilde", "kilde IN ('tittel', 'monster', 'ki', 'manuell')");
                t.HasCheckConstraint("ck_rettskilde_disposisjonstyper_kunnskapsstatus",
                    "kunnskapsstatus IN ('tekstfunn', 'normalisering', 'fortolkning', 'uavklart', 'omstridt')");
            });
            e.HasKey(x => x.Id).HasName("rettskilde_disposisjonstyper_pkey");
            e.Property(x => x.RettskildeId).HasColumnName("rettskilde_id");
            e.Property(x => x.Disposisjonstype).HasColumnName("disposisjonstype");
            e.Property(x => x.Kilde).HasColumnName("kilde");
            e.Property(x => x.Regel).HasColumnName("regel");
            e.Property(x => x.Treff).HasColumnName("treff");
            e.Property(x => x.NodeEid).HasColumnName("node_eid");
            e.Property(x => x.Kunnskapsstatus).HasColumnName("kunnskapsstatus");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.HasOne<RettskildeEntitet>().WithMany()
                .HasForeignKey(x => x.RettskildeId).OnDelete(DeleteBehavior.Cascade);
            // Én rad per (kilde, type, kilde-metode): tittel- og mønsterregelen kan begge gi «delegering» og står da hver for seg.
            e.HasIndex(x => new { x.RettskildeId, x.Disposisjonstype, x.Kilde }).IsUnique()
                .HasDatabaseName("ux_rettskilde_disposisjonstyper_rettskilde_type_kilde");
            e.HasIndex(x => x.Disposisjonstype).HasDatabaseName("ix_rettskilde_disposisjonstyper_type");
        });

        b.Entity<TekstTaggEntitet>(e =>
        {
            // [Ny, docs/39 §3] Kilden til taggen. NULL = laget før kilden ble lagret.
            e.ToTable("tekst_tagger", t => t.HasCheckConstraint("ck_tekst_tagger_kilde",
                "kilde IS NULL OR kilde IN ('manuell', 'fasit', 'monster', 'ki', 'forekomst')"));
            e.Property(x => x.Kilde).HasColumnName("kilde");
            e.Property(x => x.KildeDetalj).HasColumnName("kilde_detalj");
            e.HasIndex(x => x.Kilde).HasDatabaseName("ix_tekst_tagger_kilde");
            e.HasKey(x => x.Id).HasName("tekst_tagger_pkey");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.RettskildeId).HasColumnName("rettskilde_id");
            e.Property(x => x.NodeEid).HasColumnName("node_eid");
            e.Property(x => x.StartOffset).HasColumnName("start_offset");
            e.Property(x => x.EndOffset).HasColumnName("end_offset");
            e.Property(x => x.QuotePrefix).HasColumnName("quote_prefix");
            e.Property(x => x.QuoteExact).HasColumnName("quote_exact");
            e.Property(x => x.QuoteSuffix).HasColumnName("quote_suffix");
            e.Property(x => x.NodeTekstHash).HasColumnName("node_tekst_hash");
            e.Property(x => x.Kind).HasColumnName("kind");
            e.Property(x => x.RefId).HasColumnName("ref_id");
            e.Property(x => x.Entitetsstatus).HasColumnName("entitetsstatus").HasDefaultValue("gjeldende");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.KreverGjennomgang).HasColumnName("krever_gjennomgang").HasDefaultValue(false);

            e.HasOne<RettskildeEntitet>().WithMany()
                .HasForeignKey(x => x.RettskildeId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId);

            // VirksomhetId med i nøkkelen: to virksomheter kan tagge samme delte rettskilde-node
            // med samme offset (f.eks. begge merker samme paragraf som "vilkår", men til SINE EGNE,
            // ulike vilkårsnoder) — uten dette ville constrainten feilaktig kollidert dem, særlig
            // før ref_id er satt (nullable inntil byggesteg 2/4, altså ofte NULL for begge samtidig).
            e.HasIndex(x => new { x.VirksomhetId, x.RettskildeId, x.NodeEid, x.StartOffset, x.EndOffset, x.Kind, x.RefId })
                .IsUnique().HasDatabaseName("tekst_tagger_unik_tagg");
            e.HasIndex(x => new { x.RettskildeId, x.NodeEid }).HasDatabaseName("ix_tekst_tagger_node");
            e.HasIndex(x => x.VirksomhetId).HasDatabaseName("ix_tekst_tagger_virksomhet");
        });

        b.Entity<TaggKindKonfigurasjonEntitet>(e =>
        {
            e.ToTable("taggkind_konfigurasjon");
            e.HasKey(x => x.Id).HasName("taggkind_konfigurasjon_pkey");
            e.Property(x => x.Kode).HasColumnName("kode");
            e.Property(x => x.Navn).HasColumnName("navn");
            e.Property(x => x.Farge).HasColumnName("farge");
            e.Property(x => x.Sorteringsrekkefolge).HasColumnName("sorteringsrekkefolge");
            e.Property(x => x.Aktiv).HasColumnName("aktiv").HasDefaultValue(true);

            e.HasIndex(x => x.Kode).IsUnique().HasDatabaseName("ux_taggkind_konfigurasjon_kode");
        });

        b.Entity<ProveniensEntitet>(e =>
        {
            e.ToTable("proveniens");
            e.HasKey(x => x.Id).HasName("proveniens_pkey");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.EntitetType).HasColumnName("entitet_type");
            e.Property(x => x.EntitetId).HasColumnName("entitet_id");
            e.Property(x => x.EndretAv).HasColumnName("endret_av");
            e.Property(x => x.Dato).HasColumnName("dato").StandardNaa(sqlite);
            e.Property(x => x.Handling).HasColumnName("handling");
            e.Property(x => x.KildeReferanserJson).HasColumnName("kilde_referanser").HasColumnType(jsonKolonne);
            e.Property(x => x.AiForslagVersjon).HasColumnName("ai_forslag_versjon");
            e.Property(x => x.GodkjentAv).HasColumnName("godkjent_av");
            e.Property(x => x.ForeslattAvVirksomhetId).HasColumnName("foreslatt_av_virksomhet_id");

            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId);
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.ForeslattAvVirksomhetId);

            e.HasIndex(x => new { x.EntitetType, x.EntitetId }).HasDatabaseName("ix_proveniens_entitet");
        });

        b.Entity<TjenesteEntitet>(e =>
        {
            e.ToTable("tjenester");
            e.HasKey(x => x.Id).HasName("tjenester_pkey");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.Tittel).HasColumnName("tittel");
            e.Property(x => x.Beskrivelse).HasColumnName("beskrivelse");
            e.Property(x => x.KompetentMyndighet).HasColumnName("kompetent_myndighet");
            e.Property(x => x.Output).HasColumnName("output");
            e.Property(x => x.Tjenestetype).HasColumnName("tjenestetype");
            e.Property(x => x.Malgruppe).HasColumnName("malgruppe");
            e.Property(x => x.Kanaler).HasColumnName("kanaler");
            e.Property(x => x.Kostnad).HasColumnName("kostnad");
            e.Property(x => x.Behandlingstid).HasColumnName("behandlingstid");
            e.Property(x => x.Kontaktpunkt).HasColumnName("kontaktpunkt");
            e.Property(x => x.KonsekvensVedBrudd).HasColumnName("konsekvens_ved_brudd");
            e.Property(x => x.Sprak).HasColumnName("sprak");
            e.Property(x => x.Livshendelser).HasColumnName("livshendelser").HasDefaultValueSql("'{}'");
            e.Property(x => x.LosKlassifisering).HasColumnName("los_klassifisering");
            e.Property(x => x.Tjenesteomrade).HasColumnName("tjenesteomrade");
            e.Property(x => x.Type).HasColumnName("type");
            e.Property(x => x.Formal).HasColumnName("formal");
            e.Property(x => x.InnholdJson).HasColumnName("innhold").HasColumnType(jsonKolonne);
            e.Property(x => x.EgneInnholdselementerJson).HasColumnName("egne_innholdselementer").HasColumnType(jsonKolonne).HasDefaultValue("[]");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("utkast");
            e.Property(x => x.Versjon).HasColumnName("versjon").HasDefaultValue(1);
            e.Property(x => x.Entitetsstatus).HasColumnName("entitetsstatus").HasDefaultValue("gjeldende");
            e.Property(x => x.ErstatterId).HasColumnName("erstatter_id");
            e.Property(x => x.GyldigFra).HasColumnName("gyldig_fra");
            e.Property(x => x.GyldigTil).HasColumnName("gyldig_til");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.SistEndretAv).HasColumnName("sist_endret_av");
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");
            e.Property(x => x.RotnodeId).HasColumnName("rotnode_id");
            // [Ny, barnehagedemoen PR 2, docs/17 §5.3/§5.4 og §12]
            e.Property(x => x.Tjenestenivaa).HasColumnName("tjenestenivaa").HasDefaultValue(Tjenestenivaer.Instans);
            e.Property(x => x.GjelderForvaltningsniva).HasColumnName("gjelder_forvaltningsniva");
            e.Property(x => x.MasterTjenesteId).HasColumnName("master_tjeneste_id");
            e.Property(x => x.Godkjenning).HasColumnName("godkjenning");
            e.Property(x => x.OppdagelsesKilde).HasColumnName("oppdagelses_kilde");
            e.Property(x => x.KjenteHull).HasColumnName("kjente_hull").HasDefaultValueSql("'{}'");
            e.HasOne<TjenesteEntitet>().WithMany().HasForeignKey(x => x.MasterTjenesteId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.MasterTjenesteId).HasDatabaseName("ix_tjenester_master").HasFilter("master_tjeneste_id IS NOT NULL");
            e.HasIndex(x => new { x.Tjenestenivaa, x.GjelderForvaltningsniva }).HasDatabaseName("ix_tjenester_nivaa_type");
            e.ToTable(t =>
            {
                t.HasCheckConstraint("ck_tjenester_tjenestenivaa", "tjenestenivaa IN ('master', 'instans')");
                t.HasCheckConstraint("ck_tjenester_nivaa_konsistens",
                    "(tjenestenivaa = 'master' AND virksomhet_id IS NULL AND gjelder_forvaltningsniva IS NOT NULL AND master_tjeneste_id IS NULL)"
                    + " OR (tjenestenivaa = 'instans' AND virksomhet_id IS NOT NULL AND gjelder_forvaltningsniva IS NULL)");
                t.HasCheckConstraint("ck_tjenester_godkjenning",
                    "godkjenning IS NULL OR godkjenning IN ('godkjent', 'faglig_vurdert', 'maskinelt_foreslatt', 'manuelt_foreslatt', 'avvist')");
            });

            // Cascade som før (FK-en var påkrevd); en master har ingen eier og berøres ikke.
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId).OnDelete(DeleteBehavior.Cascade);
            // [Endret, 2026-08-29] Var uspesifisert (dermed Postgres NO ACTION/Restrict) — oppdaget via
            // kodegjennomgang at TjenesteregisterTjeneste.SlettForslagAsync sin hard-sletting av en
            // ubehandlet forslag-tjeneste ville kastet en ufanget FK-brudd-exception (500, ikke den
            // dokumenterte 400) dersom en ANNEN, ekte tjeneste tilfeldigvis hadde ErstatterId satt til
            // nettopp DEN forslag-raden. SetNull (ikke Cascade) — å slette en aldri-godkjent forslag-rad
            // skal aldri kaskadere til å slette en ekte, urelatert tjeneste; det andre-siden-tjenesten
            // mister bare den (uansett meningsløse) "erstatter en slettet forslag-rad"-referansen.
            e.HasOne<TjenesteEntitet>().WithMany().HasForeignKey(x => x.ErstatterId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<RegelnodeEntitet>().WithMany().HasForeignKey(x => x.RotnodeId);
            e.HasIndex(x => x.VirksomhetId).HasDatabaseName("ix_tjenester_virksomhet");
        });

        b.Entity<HandlingEntitet>(e =>
        {
            e.ToTable("handlinger");
            e.HasKey(x => x.Id).HasName("handlinger_pkey");
            e.Property(x => x.TjenesteId).HasColumnName("tjeneste_id");
            e.Property(x => x.Navn).HasColumnName("navn");
            e.Property(x => x.Handlingstype).HasColumnName("handlingstype");
            e.Property(x => x.Bruksomraade).HasColumnName("bruksomraade");
            e.Property(x => x.UtfortAv).HasColumnName("utfort_av");
            e.Property(x => x.RotnodeId).HasColumnName("rotnode_id");
            e.Property(x => x.KanalerJson).HasColumnName("kanaler").HasColumnType(jsonKolonne).HasDefaultValue("[]");
            e.Property(x => x.BehandlingstidJson).HasColumnName("behandlingstid").HasColumnType(jsonKolonne).HasDefaultValue("{}");
            e.Property(x => x.KostnadJson).HasColumnName("kostnad").HasColumnType(jsonKolonne).HasDefaultValue("{}");
            e.Property(x => x.VedleggJson).HasColumnName("vedlegg").HasColumnType(jsonKolonne).HasDefaultValue("[]");
            e.Property(x => x.VeiledningstekstJson).HasColumnName("veiledningstekst").HasColumnType(jsonKolonne).HasDefaultValue("[]");
            e.Property(x => x.ArsakerJson).HasColumnName("arsaker").HasColumnType(jsonKolonne).HasDefaultValue("[]");
            e.Property(x => x.ResultatJson).HasColumnName("resultat").HasColumnType(jsonKolonne).HasDefaultValue("{}");
            e.Property(x => x.Merknad).HasColumnName("merknad");
            e.Property(x => x.EksternKildeId).HasColumnName("ekstern_kilde_id");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("utkast");
            e.Property(x => x.Versjon).HasColumnName("versjon").HasDefaultValue(1);
            e.Property(x => x.Entitetsstatus).HasColumnName("entitetsstatus").HasDefaultValue("gjeldende");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.SistEndretAv).HasColumnName("sist_endret_av");
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");

            e.HasOne<TjenesteEntitet>().WithMany().HasForeignKey(x => x.TjenesteId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RegelnodeEntitet>().WithMany().HasForeignKey(x => x.RotnodeId);
            e.HasOne<EksternKildeEntitet>().WithMany().HasForeignKey(x => x.EksternKildeId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => x.TjenesteId).HasDatabaseName("ix_handlinger_tjeneste");
            // Unik KUN for ikke-null verdier (partial index, samme standard-SQL-syntaks på begge
            // profiler) — de aller fleste handlinger er håndskrevne og har EksternKildeId = null, som
            // ellers ville kollidert i en vanlig unik indeks.
            // [ENDRET, issue #294] Var UNIK på EksternKildeId ALENE — utvidet til (EksternKildeId,
            // TjenesteId) for å tillate at ÉN EksternKilde-rad (typisk en statsforvalter_tjeneste med
            // flere tilbys_av-embeter) lovlig gir opphav til FLERE Handling-rader, én under HVERT
            // tilbyder-embetes egen plassholder-Tjeneste — se EksternTjenestelisteHandlingSeed sin
            // klassekommentar punkt (b). Fortsatt unik PER (kilde, tjeneste)-par, så en gjentatt
            // kjøring av samme seed mot samme tjeneste fortsatt er idempotent, ikke en ny duplikatrad.
            e.HasIndex(x => new { x.EksternKildeId, x.TjenesteId }).IsUnique().HasDatabaseName("ux_handlinger_ekstern_kilde")
                .HasFilter("ekstern_kilde_id IS NOT NULL");
        });

        b.Entity<TjenesteRegelverksreferanseEntitet>(e =>
        {
            e.ToTable("tjeneste_regelverksreferanser");
            e.HasKey(x => x.Id).HasName("tjeneste_regelverksreferanser_pkey");
            e.Property(x => x.TjenesteId).HasColumnName("tjeneste_id");
            e.Property(x => x.TilRettskildeId).HasColumnName("til_rettskilde_id");
            e.Property(x => x.TilEid).HasColumnName("til_eid");
            e.Property(x => x.Felt).HasColumnName("felt");

            e.HasOne<TjenesteEntitet>().WithMany().HasForeignKey(x => x.TjenesteId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.TilRettskildeId);

            // To partial unike indekser i stedet for én (2026-08-27, Felt-utvidelsen) — Postgres/
            // SQLite sin vanlige UNIQUE-semantikk regner NULL != NULL, så en enkelt indeks som
            // inkluderte Felt ville sluppet gjennom ubegrensede duplikater av den FLATE listen
            // (Felt IS NULL, dagens/opprinnelige oppførsel). Samme partial-indeks-teknikk som
            // AltinnBrukerId/EksternKildeId bruker et annet sted i denne filen.
            e.HasIndex(x => new { x.TjenesteId, x.TilRettskildeId, x.TilEid }).IsUnique()
                .HasDatabaseName("ux_tjeneste_regelverksreferanser").HasFilter("felt IS NULL");
            e.HasIndex(x => new { x.TjenesteId, x.TilRettskildeId, x.TilEid, x.Felt }).IsUnique()
                .HasDatabaseName("ux_tjeneste_regelverksreferanser_felt").HasFilter("felt IS NOT NULL");
        });

        // [Ny, issue #286] Se Entiteter.cs sin klassekommentar for hele resonnementet (samme
        // kandidatkø-mønster som BegrepDefinisjonRelasjonKandidatEntitet, issue #212).
        b.Entity<TjenesteRegelverksreferanseForslagEntitet>(e =>
        {
            e.ToTable("tjeneste_regelverksreferanse_forslag", t =>
            {
                t.HasCheckConstraint("ck_tjeneste_regelverksreferanse_forslag_status", "status IN ('Venter', 'Godkjent', 'Avvist')");
            });
            e.HasKey(x => x.Id).HasName("tjeneste_regelverksreferanse_forslag_pkey");
            e.Property(x => x.TjenesteId).HasColumnName("tjeneste_id");
            e.Property(x => x.TilRettskildeId).HasColumnName("til_rettskilde_id");
            e.Property(x => x.TilEid).HasColumnName("til_eid");
            e.Property(x => x.Felt).HasColumnName("felt");
            e.Property(x => x.Begrunnelse).HasColumnName("begrunnelse");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("Venter");
            e.Property(x => x.AiForslagVersjon).HasColumnName("ai_forslag_versjon");
            e.Property(x => x.KildeReferanserJson).HasColumnName("kilde_referanser_json").HasColumnType("jsonb");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.BehandletAv).HasColumnName("behandlet_av");
            e.Property(x => x.BehandletTidspunkt).HasColumnName("behandlet_tidspunkt");

            e.HasOne<TjenesteEntitet>().WithMany().HasForeignKey(x => x.TjenesteId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.TilRettskildeId);

            // Dedup uavhengig av status (aldri foreslå NØYAKTIG samme (tjeneste, rettskilde, eId) på
            // nytt selv om et tidligere forslag om samme par allerede ble Avvist/Godkjent) — Felt er
            // bevisst UTENFOR indeksen (alltid null her, se Entiteter.cs), ikke fordi Postgres/SQLite sin
            // NULL != NULL-semantikk ville brutt dedup (samme fallgruve som de to partial-indeksene over),
            // men fordi vi her faktisk ØNSKER treff selv om Felt en dag blir tatt i bruk.
            e.HasIndex(x => new { x.TjenesteId, x.TilRettskildeId, x.TilEid }).IsUnique()
                .HasDatabaseName("ux_tjeneste_regelverksreferanse_forslag_par");
        });

        b.Entity<HandlingRegelverksreferanseEntitet>(e =>
        {
            e.ToTable("handling_regelverksreferanser");
            e.HasKey(x => x.Id).HasName("handling_regelverksreferanser_pkey");
            e.Property(x => x.HandlingId).HasColumnName("handling_id");
            e.Property(x => x.TilRettskildeId).HasColumnName("til_rettskilde_id");
            e.Property(x => x.TilEid).HasColumnName("til_eid");
            e.Property(x => x.KildeHenvisningFritekst).HasColumnName("kilde_henvisning_fritekst");

            e.HasOne<HandlingEntitet>().WithMany().HasForeignKey(x => x.HandlingId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.TilRettskildeId);

            e.HasIndex(x => new { x.HandlingId, x.TilRettskildeId, x.TilEid }).IsUnique()
                .HasDatabaseName("ux_handling_regelverksreferanser");
        });

        // [Ny, issue #290] Se Entiteter.cs sin klassekommentar — samme kandidatkø-mønster som
        // TjenesteRegelverksreferanseForslagEntitet (issue #286), her for Handling-oppgradering.
        b.Entity<HandlingRegelverksreferanseForslagEntitet>(e =>
        {
            e.ToTable("handling_regelverksreferanse_forslag", t =>
            {
                t.HasCheckConstraint("ck_handling_regelverksreferanse_forslag_status", "status IN ('Venter', 'Godkjent', 'Avvist')");
            });
            e.HasKey(x => x.Id).HasName("handling_regelverksreferanse_forslag_pkey");
            e.Property(x => x.HandlingId).HasColumnName("handling_id");
            e.Property(x => x.TilRettskildeId).HasColumnName("til_rettskilde_id");
            e.Property(x => x.TilEid).HasColumnName("til_eid");
            e.Property(x => x.Begrunnelse).HasColumnName("begrunnelse");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("Venter");
            e.Property(x => x.AiForslagVersjon).HasColumnName("ai_forslag_versjon");
            e.Property(x => x.KildeReferanserJson).HasColumnName("kilde_referanser_json").HasColumnType("jsonb");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.BehandletAv).HasColumnName("behandlet_av");
            e.Property(x => x.BehandletTidspunkt).HasColumnName("behandlet_tidspunkt");

            e.HasOne<HandlingEntitet>().WithMany().HasForeignKey(x => x.HandlingId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.TilRettskildeId);

            // Dedup uavhengig av status — samme begrunnelse som ux_tjeneste_regelverksreferanse_forslag_par.
            e.HasIndex(x => new { x.HandlingId, x.TilRettskildeId, x.TilEid }).IsUnique()
                .HasDatabaseName("ux_handling_regelverksreferanse_forslag_par");
        });

        b.Entity<HandlingTjenesteEntitet>(e =>
        {
            e.ToTable("handling_tjenester");
            e.HasKey(x => x.Id).HasName("handling_tjenester_pkey");
            e.Property(x => x.HandlingId).HasColumnName("handling_id");
            e.Property(x => x.TjenesteId).HasColumnName("tjeneste_id");

            e.HasOne<HandlingEntitet>().WithMany().HasForeignKey(x => x.HandlingId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<TjenesteEntitet>().WithMany().HasForeignKey(x => x.TjenesteId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.HandlingId, x.TjenesteId }).IsUnique().HasDatabaseName("ux_handling_tjenester");
        });

        b.Entity<HendelseEntitet>(e =>
        {
            e.ToTable("hendelser");
            e.HasKey(x => x.Id).HasName("hendelser_pkey");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.Navn).HasColumnName("navn");
            e.Property(x => x.Type).HasColumnName("type");
            e.Property(x => x.Beskrivelse).HasColumnName("beskrivelse");
            e.Property(x => x.Versjon).HasColumnName("versjon").HasDefaultValue(1);
            e.Property(x => x.Entitetsstatus).HasColumnName("entitetsstatus").HasDefaultValue("gjeldende");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.SistEndretAv).HasColumnName("sist_endret_av");
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");

            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId);
            e.HasIndex(x => x.VirksomhetId).HasDatabaseName("ix_hendelser_virksomhet");
        });

        b.Entity<TjenesteHendelseEntitet>(e =>
        {
            e.ToTable("tjeneste_hendelser");
            e.HasKey(x => x.Id).HasName("tjeneste_hendelser_pkey");
            e.Property(x => x.TjenesteId).HasColumnName("tjeneste_id");
            e.Property(x => x.HendelseId).HasColumnName("hendelse_id");

            e.HasOne<TjenesteEntitet>().WithMany().HasForeignKey(x => x.TjenesteId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<HendelseEntitet>().WithMany().HasForeignKey(x => x.HendelseId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.TjenesteId, x.HendelseId }).IsUnique().HasDatabaseName("ux_tjeneste_hendelser");
        });

        b.Entity<TjenesteavhengighetEntitet>(e =>
        {
            // Nøyaktig én av til_tjeneste_id/til_ekstern_referanse_id (2026-08-19,
            // feature/tjenesteavhengighet-ekstern-referanse) — se TjenesteavhengighetEntitets klassekommentar.
            // Samme "aldri stol på DB-constraint-en alene for en lesbar feilmelding" som ellers i kodebasen:
            // OpprettAsync validerer det samme defensivt i C# FØR raden når så langt som SaveChangesAsync.
            e.ToTable("tjenesteavhengigheter", t => t.HasCheckConstraint(
                "ck_tjenesteavhengigheter_ett_mal",
                "(til_tjeneste_id IS NOT NULL AND til_ekstern_referanse_id IS NULL) OR " +
                "(til_tjeneste_id IS NULL AND til_ekstern_referanse_id IS NOT NULL)"));
            e.HasKey(x => x.Id).HasName("tjenesteavhengigheter_pkey");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.FraTjenesteId).HasColumnName("fra_tjeneste_id");
            e.Property(x => x.TilTjenesteId).HasColumnName("til_tjeneste_id");
            e.Property(x => x.TilEksternReferanseId).HasColumnName("til_ekstern_referanse_id");
            e.Property(x => x.Rel).HasColumnName("rel");
            e.Property(x => x.HendelseId).HasColumnName("hendelse_id");
            e.Property(x => x.Beskrivelse).HasColumnName("beskrivelse");
            e.Property(x => x.Entitetsstatus).HasColumnName("entitetsstatus").HasDefaultValue("gjeldende");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);

            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId);
            e.HasOne<TjenesteEntitet>().WithMany().HasForeignKey(x => x.FraTjenesteId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<TjenesteEntitet>().WithMany().HasForeignKey(x => x.TilTjenesteId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<EksternTjenestereferanseEntitet>().WithMany().HasForeignKey(x => x.TilEksternReferanseId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<HendelseEntitet>().WithMany().HasForeignKey(x => x.HendelseId);
            e.HasIndex(x => x.FraTjenesteId).HasDatabaseName("ix_tjenesteavhengigheter_fra");
            e.HasIndex(x => x.TilTjenesteId).HasDatabaseName("ix_tjenesteavhengigheter_til");
            e.HasIndex(x => x.TilEksternReferanseId).HasDatabaseName("ix_tjenesteavhengigheter_til_ekstern");
        });

        // [FJERNET, issue #311] virksomhet_relasjoner (ux_virksomhet_relasjoner_fra_til_type m.fl.) — R-kanter
        // i strukturkanter, se StrukturkantEntitet.

        b.Entity<RelasjonsTypeKonfigurasjonEntitet>(e =>
        {
            e.ToTable("relasjonstype_konfigurasjon", t =>
            {
                // [ENDRET, issue #353] + 'P' (plikt overfor motpart). [ENDRET, issue #368] + 'F' (oppgave/funksjon).
                t.HasCheckConstraint("ck_relasjonstype_konfigurasjon_kategori", "kategori IN ('R', 'K', 'P', 'F', 'M', 'O', 'A', 'G', 'I', 'T')");
                // [Ny, issue #341] Familie og fvl-kategori finnes bare på kompetansetyper.
                // [ENDRET, issue #352, Johanns beslutning 2026-10-08] 'personell' heter 'oppnevning'.
                t.HasCheckConstraint("ck_relasjonstype_konfigurasjon_familie",
                    "familie IS NULL OR (kategori = 'K' AND familie IN ('struktur', 'oppnevning', 'styring', 'normgivning', "
                    + "'kontroll', 'klage_overproving', 'vedtak', 'sanksjon'))");
                t.HasCheckConstraint("ck_relasjonstype_konfigurasjon_fvl_kategori",
                    "fvl_kategori IS NULL OR (kategori = 'K' AND fvl_kategori IN ('forskrift', 'enkeltvedtak', 'ikke_vedtak'))");
                // [Ny, issue #367 AC6] Gyldighetstid bare sammen med en fvl-kategori, og fra <= til.
                t.HasCheckConstraint("ck_relasjonstype_konfigurasjon_fvl_gyldighet",
                    "(fvl_kategori IS NOT NULL OR (fvl_kategori_hjemmel IS NULL AND fvl_kategori_gjelder_fra IS NULL AND fvl_kategori_gjelder_til IS NULL)) "
                    + "AND (fvl_kategori_gjelder_fra IS NULL OR fvl_kategori_gjelder_til IS NULL OR fvl_kategori_gjelder_fra <= fvl_kategori_gjelder_til)");
            });
            e.HasKey(x => x.Id).HasName("relasjonstype_konfigurasjon_pkey");
            // [Ny, issue #311] Kategori — identiteten er (kategori, kode), se RelasjonsTypeKonfigurasjonEntitet.
            e.Property(x => x.Kategori).HasColumnName("kategori").HasDefaultValue("R");
            e.Property(x => x.Kode).HasColumnName("kode");
            // [Ny, issue #352-tillegg] Saksavhengig type (G settes_med) — se RelasjonsTypeKonfigurasjonEntitet.Saksavhengig.
            e.Property(x => x.Saksavhengig).HasColumnName("saksavhengig").HasDefaultValue(false);
            e.Property(x => x.FraVisningsmal).HasColumnName("fra_visningsmal");
            e.Property(x => x.TilVisningsmal).HasColumnName("til_visningsmal");
            e.Property(x => x.Sorteringsrekkefolge).HasColumnName("sorteringsrekkefolge");
            e.Property(x => x.Aktiv).HasColumnName("aktiv").HasDefaultValue(true);
            e.Property(x => x.Familie).HasColumnName("familie");
            e.Property(x => x.FvlKategori).HasColumnName("fvl_kategori");
            // [Ny, issue #367 AC6] Gyldighetstiden til lovdefinisjonen fvl-kategorien bygger på.
            e.Property(x => x.FvlKategoriHjemmel).HasColumnName("fvl_kategori_hjemmel");
            e.Property(x => x.FvlKategoriGjelderFra).HasColumnName("fvl_kategori_gjelder_fra");
            e.Property(x => x.FvlKategoriGjelderTil).HasColumnName("fvl_kategori_gjelder_til");
            // [ENDRET, issue #311] Var unik på kode alene — se Kategori over.
            e.HasIndex(x => new { x.Kategori, x.Kode }).IsUnique().HasDatabaseName("ux_relasjonstype_konfigurasjon_kategori_kode");
        });

        b.Entity<EksternTjenestereferanseEntitet>(e =>
        {
            e.ToTable("eksterne_tjenestereferanser");
            e.HasKey(x => x.Id).HasName("eksterne_tjenestereferanser_pkey");
            e.Property(x => x.Organisasjonsnummer).HasColumnName("organisasjonsnummer");
            e.Property(x => x.Navn).HasColumnName("navn");
            e.Property(x => x.Url).HasColumnName("url");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);

            // Ikke unik — (organisasjonsnummer, navn) er idempotent-nøkkelen OpprettAsync matcher på i C#,
            // men to forskjellige plassholdere for SAMME org (ulikt navn) er fullt gyldig og forventet.
            e.HasIndex(x => new { x.Organisasjonsnummer, x.Navn }).HasDatabaseName("ix_eksterne_tjenestereferanser_orgnr_navn");
        });

        b.Entity<HandbokRettskildeomfangEntitet>(e =>
        {
            e.ToTable("handbok_rettskildeomfang");
            e.HasKey(x => x.Id).HasName("handbok_rettskildeomfang_pkey");
            e.Property(x => x.HandbokId).HasColumnName("handbok_id");
            e.Property(x => x.TilRettskildeId).HasColumnName("til_rettskilde_id");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);

            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.HandbokId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.TilRettskildeId);

            e.HasIndex(x => new { x.HandbokId, x.TilRettskildeId }).IsUnique()
                .HasDatabaseName("ux_handbok_rettskildeomfang");
        });

        b.Entity<BegrepEntitet>(e =>
        {
            e.ToTable("begreper", t =>
            {
                // [ENDRET, issue #203 pkt. 2] 'administrativ_inndeling' lagt til — se BegrepEntitet.Begrepskategori.
                // [ENDRET, issue #310] 'klasse'/'rolle'/'omrade'/'organ' lagt til, 'administrativ_inndeling'
                // fjernet (slått inn i 'omrade' av migrasjonen InnforNodetypeakse). 'gruppe' står IGJEN:
                // andre miljøer kan ha rader som ikke er reklassifisert ennå — fjernes i en senere runde
                // når en måling viser 0 'gruppe'-rader overalt. Speilet av Nodetyper.MedGruppefunksjon.
                // [ENDRET, issue #311] 'organ' fjernet — organ-begrepene er navneformer for organ-
                // virksomheter (migrasjonen InnforStrukturkanttabell, Johanns beslutning på #311).
                t.HasCheckConstraint(
                    "ck_begreper_begrepskategori",
                    "begrepskategori IS NULL OR begrepskategori IN "
                    + "('virksomhet', 'gruppe', 'klasse', 'rolle', 'omrade')");
                // [Ny, issue #312 «områderegister», 2026-10-08] Områdetypen er lukket (Omradetyper.Alle) og finnes
                // bare på områder; en kode krever en type (koden er bare unik innenfor typen).
                // [ENDRET, issue #463, 2026-11-17] + 'rike' (Norge, Grl. § 1), migrasjonen NorgeRike.
                t.HasCheckConstraint(
                    "ck_begreper_omradetype",
                    "omradetype IS NULL OR (begrepskategori = 'omrade' AND omradetype IN "
                    + "('fylke', 'kommune', 'tettsted', 'lagsogn', 'lagdomme', 'helseregion', 'annet', 'rike'))");
                t.HasCheckConstraint("ck_begreper_omradekode", "omradekode IS NULL OR omradetype IS NOT NULL");
                // [Ny, navneformgrunn-runden, 2026-09-07] Samme lukkede-vokabular-mønster som
                // ck_begreper_begrepskategori rett over. NULL er BEVISST gyldig: alle rader som fantes
                // før denne runden beholder NULL (ingen datamigrering, ingen gjettet verdi) — se
                // BegrepEntitet.Navneformgrunn sin kommentar.
                // [ENDRET, registernavn-runden, 2026-09-08] 'parallellnavn' lagt til — et likestilt
                // offisielt navn på et ANNET SPRÅK for samme virksomhet, hentet fra Kartverkets SSR
                // (f.eks. «Gáivuona suohkan» ved siden av «Kåfjord kommune»). Se
                // VirksomhetRegisternavnSynkTjeneste for hvordan SSRs språkfelt avgjør grunnen.
                t.HasCheckConstraint(
                    "ck_begreper_navneformgrunn",
                    "navneformgrunn IS NULL OR navneformgrunn IN "
                    + "('gjeldende', 'utgatt', 'kortform', 'feilskriving', 'parallellnavn', 'generisk')");
                // [ENDRET, issue #378 B4] + 'generisk' (én rad per term for hele korpuset). En generisk navneform peker ikke på én
                // virksomhet — referenten bindes per rettskilde (navneform_bindinger).
                t.HasCheckConstraint(
                    "ck_begreper_generisk_uten_referanse",
                    "navneformgrunn IS DISTINCT FROM 'generisk' OR (begrepskategori = 'virksomhet' AND virksomhet_referanse_id IS NULL)");
                // [Ny, issue #384] Utledet medlemskap finnes bare på klasser, og regelen er lukket (Klasseregler.Alle).
                // [ENDRET, issue #442] + omraderegister_fylkeskommune og organiseringsvedtak_departement (migrasjonen KlasserFylkeskommuneOgDepartement).
                t.HasCheckConstraint(
                    "ck_begreper_medlemskapsregel",
                    "medlemskapsregel IS NULL OR (begrepskategori = 'klasse' AND medlemskapsregel IN "
                    + "('omraderegister_kommune', 'omraderegister_fylkeskommune', 'organiseringsvedtak_departement'))");
                // [Ny, issue #384] Kunnskapsstatus for begrepet selv. Tekstfunn og normalisering krever hjemmel; begrepet har ingen
                // felt for det de andre statusene krever (BegrepEntitet.Kunnskapsstatus).
                // [ENDRET, issue #385] + fortolkning (begrunnelse og minst ett tolkningsargument) og eksternt dokumentert (kilde utenfor
                // korpus) — begrepet har nå feltene de krever. Avledet og foreldet avvises fortsatt (ingen premisser, ingen revisjon).
                t.HasCheckConstraint(
                    "ck_begreper_kunnskapsstatus",
                    "kunnskapsstatus IS NULL OR (kunnskapsstatus IN ('tekstfunn', 'normalisering') AND lovreferanse_eid IS NOT NULL) "
                    + "OR (kunnskapsstatus = 'eksternt_dokumentert' AND kilde_utenfor_korpus_tekst IS NOT NULL) "
                    + (sqlite ? "OR (kunnskapsstatus = 'fortolkning' AND begrunnelse IS NOT NULL) "
                              : "OR (kunnskapsstatus = 'fortolkning' AND begrunnelse IS NOT NULL AND cardinality(tolkningsargumenter) > 0) ")
                    + "OR kunnskapsstatus IN ('uavklart', 'omstridt')");
                // [Ny, issue #385] Godkjenning (BegrepEntitet.Godkjenning). NULL = registrert før #385.
                t.HasCheckConstraint("ck_begreper_godkjenning",
                    "godkjenning IS NULL OR godkjenning IN ('maskinelt_foreslatt', 'manuelt_foreslatt', 'faglig_vurdert', 'godkjent', 'avvist')");
                t.HasCheckConstraint("ck_begreper_avvisning_begrunnelse", "avvisning_begrunnelse IS NULL OR godkjenning = 'avvist'");
                // [Ny, issue #385] Kilde utenfor korpus som strukturkantene: type og dokumentasjon fra de lukkede listene, teksten påkrevd,
                // og aldri samtidig med en hjemmel-eId (ELLER i streng forstand, Johanns beslutning 2026-10-07).
                t.HasCheckConstraint("ck_begreper_kilde",
                    "kilde_utenfor_korpus_type IS NULL OR (lovreferanse_eid IS NULL AND kilde_utenfor_korpus_tekst IS NOT NULL "
                    + "AND kilde_utenfor_korpus_dokumentasjon IN ('primaer', 'sekundaer') AND kilde_utenfor_korpus_type IN "
                    + "('kgl_res', 'instruks', 'tildelingsbrev', 'vedtekter', 'styrevedtak', 'forarbeider', 'nettside_annet', 'register'))");
                // [Ny, issue #441, bygget i #440 PR 2] Hjemmelens art (BegrepEntitet.HjemmelArt): lukket liste, og bare med en hjemmel.
                t.HasCheckConstraint("ck_begreper_hjemmel_art",
                    "hjemmel_art IS NULL OR (hjemmel_art IN ('oppretting', 'navnevedtak') AND lovreferanse_eid IS NOT NULL)");
            });
            e.HasKey(x => x.Id).HasName("begreper_pkey");
            e.Property(x => x.HjemmelArt).HasColumnName("hjemmel_art"); // [Ny, #441/#440 PR 2]
            e.Property(x => x.Medlemskapsregel).HasColumnName("medlemskapsregel");
            e.Property(x => x.Kunnskapsstatus).HasColumnName("kunnskapsstatus");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            // [Ny, issue #385] Navneformen som modellutsagn — se BegrepEntitet.Godkjenning.
            e.Property(x => x.Godkjenning).HasColumnName("godkjenning");
            e.Property(x => x.KildeUtenforKorpusTekst).HasColumnName("kilde_utenfor_korpus_tekst");
            e.Property(x => x.KildeUtenforKorpusType).HasColumnName("kilde_utenfor_korpus_type");
            e.Property(x => x.KildeUtenforKorpusDokumentasjon).HasColumnName("kilde_utenfor_korpus_dokumentasjon");
            e.Property(x => x.KildeUtenforKorpusLenker).HasColumnName("kilde_utenfor_korpus_lenker");
            e.Property(x => x.Begrunnelse).HasColumnName("begrunnelse");
            e.Property(x => x.Tolkningsargumenter).HasColumnName("tolkningsargumenter");
            e.Property(x => x.OppdagelsesKilde).HasColumnName("oppdagelses_kilde");
            e.Property(x => x.AvvisningBegrunnelse).HasColumnName("avvisning_begrunnelse");
            e.Property(x => x.Begrepskategori).HasColumnName("begrepskategori");
            e.Property(x => x.VirksomhetReferanseId).HasColumnName("virksomhet_referanse_id");
            e.Property(x => x.Navneformgrunn).HasColumnName("navneformgrunn");
            e.Property(x => x.LovkildeId).HasColumnName("lovkilde_id");
            e.Property(x => x.Omradetype).HasColumnName("omradetype");
            e.Property(x => x.Omradekode).HasColumnName("omradekode");
            e.Property(x => x.Term).HasColumnName("term");
            e.Property(x => x.Definisjon).HasColumnName("definisjon");
            e.Property(x => x.LovreferanseEid).HasColumnName("lovreferanse_eid");
            e.Property(x => x.GjelderFor).HasColumnName("gjelder_for");
            e.Property(x => x.KodelisteReferanseId).HasColumnName("kodeliste_referanse_id");
            e.Property(x => x.SkosUrl).HasColumnName("skos_url");
            e.Property(x => x.Begrepstype).HasColumnName("begrepstype");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("utkast");
            e.Property(x => x.Versjon).HasColumnName("versjon").HasDefaultValue(1);
            e.Property(x => x.Entitetsstatus).HasColumnName("entitetsstatus").HasDefaultValue("gjeldende");
            e.Property(x => x.ErstatterId).HasColumnName("erstatter_id");
            e.Property(x => x.GyldigFra).HasColumnName("gyldig_fra");
            e.Property(x => x.GyldigTil).HasColumnName("gyldig_til");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.SistEndretAv).HasColumnName("sist_endret_av");
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");

            // OnDelete(Cascade) uttrykkelig satt: da VirksomhetId var Guid (påkrevd) defaultet EF Core
            // selv til Cascade her; nå den er Guid? (valgfri, docs/20 §2.3) ville EF's DEFAULT for en
            // valgfri relasjon endret oppførselen stille (til Restrict/SetNull) — uttrykkelig Cascade
            // bevarer eksakt samme oppførsel som før for ordinære fakta-/handlingsbegrep.
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetReferanseId);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.LovkildeId);
            e.HasOne<BegrepEntitet>().WithMany().HasForeignKey(x => x.ErstatterId);
            e.HasOne<KodelisteEntitet>().WithMany().HasForeignKey(x => x.KodelisteReferanseId);
            e.HasIndex(x => x.VirksomhetId).HasDatabaseName("ix_begreper_virksomhet");
            e.HasIndex(x => x.VirksomhetReferanseId).HasDatabaseName("ix_begreper_virksomhet_referanse");
            // Gruppebegrepets identitet er (Term, LovkildeId) sammen (docs/20 §2.4) — samme gruppenavn i
            // to ulike lover er to ulike rader, men samme gruppenavn i SAMME lov skal ikke kunne
            // dupliseres. Partiell (kun Begrepskategori='gruppe') og Entitetsstatus-filtrert, samme
            // mønster som andre "unik blant gjeldende"-indekser i denne filen.
            // [Rettet, issue #203 pkt. 2] To filtrerte unik-indekser over NØYAKTIG samme kolonnepar
            // (Term, LovkildeId) — én per kategori som scopes slik. EF Core identifiserer en indeks på
            // PROPERTY-LISTEN alene når HasIndex kalles uten et eksplisitt navn i selve kallet; et andre
            // HasIndex-kall med samme property-liste rekonfigurerer da BARE den samme indeksen i stedet
            // for å opprette en ny (bekreftet ved en generert migrasjon som stille MISTET
            // ux_begreper_gruppebegrep_term_lovkilde — se PR-beskrivelsen). Løsningen er å gi navnet
            // ALLEREDE i selve HasIndex-kallet (overloaden som tar `name`), som EF bruker som del av
            // indeksens IDENTITET, ikke bare som DB-navn — det er det som faktisk skiller de to fra
            // hverandre i modellen.
            // [ENDRET, issue #310] Filteret dekker nå ALLE kategoriene med gruppefunksjon
            // (Nodetyper.MedGruppefunksjon), ikke bare 'gruppe' — og indeksene er omdøpt fra «gruppebegrep»
            // til «nodebegrep». Én felles indeks, ikke én per type: «reguleringsmyndighet» i energiloven skal
            // ikke kunne finnes BÅDE som rolle og som klasse — det er samme begrep feilregistrert to ganger,
            // ikke to begrep. Den separate administrativ_inndeling-indeksen under er fjernet av samme grunn
            // ('administrativ_inndeling' er slått inn i 'omrade', som dekkes her).
            // [ENDRET, issue #312 «områderegister», 2026-10-08] Begge term-indeksene gjelder nå bare begrep UTEN
            // områdetype. Et registrert område har en annen identitet — (omradetype, omradekode) blant gjeldende rader,
            // eller (omradetype, term) for områder teksten navngir uten kode — fordi navnet ikke er unikt: Herøy og
            // Våler er to kommuner hver, og «Oslo» er både fylke og kommune (docs/33 §3 funn 9). Uten unntaket ville
            // den andre Herøy-raden velte på ux_begreper_nodebegrep_fast_term.
            e.HasIndex(x => new { x.Term, x.LovkildeId }, "ux_begreper_nodebegrep_term_lovkilde").IsUnique()
                .HasFilter("begrepskategori IN ('gruppe', 'klasse', 'rolle', 'omrade') AND entitetsstatus = 'gjeldende' AND omradetype IS NULL");
            // [Ny, issue #298 AC4] Postgres' unik-indeks behandler NULL som DISTINKT fra enhver annen
            // NULL — to gruppebegrep-rader med LovkildeId IS NULL og NØYAKTIG samme Term ville derfor
            // IKKE blitt stoppet av indeksen rett over (den sammenligner (Term, LovkildeId) PARVIS, og
            // (term, null) == (term, null) er aldri sant for Postgres i denne sammenhengen). Fast,
            // nasjonalt gruppebegrep (issue #298, lovkildeId=null) trenger derfor sin EGEN delvise
            // unike indeks, scopet til NETTOPP den null-grenen, på Term alene.
            // [ENDRET, issue #310] Samme utvidelse/omdøping som indeksen over — «Den faste og den
            // lovspesifikke identiteten fra #298 gjelder alle tre» (issuens utforming).
            // [Ny, issue #378 B4] Én generisk navneform per term for hele korpuset (termen lagres med små bokstaver, se
            // GeneriskNavneformTjeneste).
            e.HasIndex(x => x.Term, "ux_begreper_generisk_term").IsUnique()
                .HasFilter("navneformgrunn = 'generisk' AND entitetsstatus = 'gjeldende'");
            e.HasIndex(x => x.Term, "ux_begreper_nodebegrep_fast_term").IsUnique()
                .HasFilter("begrepskategori IN ('gruppe', 'klasse', 'rolle', 'omrade') AND entitetsstatus = 'gjeldende' AND lovkilde_id IS NULL AND omradetype IS NULL");
            // [Ny, issue #312] Identiteten til et registrert område med kode: «nummer innen gyldig inndeling» — én
            // gjeldende rad per (type, kode). En kommune som får nytt nummer får ny rad; den gamle får GyldigTil.
            e.HasIndex(x => new { x.Omradetype, x.Omradekode }, "ux_begreper_omrade_type_kode").IsUnique()
                .HasFilter("begrepskategori = 'omrade' AND entitetsstatus = 'gjeldende' AND gyldig_til IS NULL AND omradekode IS NOT NULL");
            // [Ny, issue #312] Områder teksten navngir uten kode (lagsogn, lagdømme, helseregion): (type, term).
            e.HasIndex(x => new { x.Omradetype, x.Term }, "ux_begreper_omrade_type_term_ukodet").IsUnique()
                .HasFilter("begrepskategori = 'omrade' AND entitetsstatus = 'gjeldende' AND gyldig_til IS NULL AND omradetype IS NOT NULL AND omradekode IS NULL");
            // [Ny, issue #384] Én gjeldende klasse per medlemskapsregel — klassen «kommune» finnes på regelen, ikke på navnet.
            e.HasIndex(x => x.Medlemskapsregel, "ux_begreper_medlemskapsregel").IsUnique()
                .HasFilter("medlemskapsregel IS NOT NULL AND entitetsstatus = 'gjeldende'");
            // [FJERNET, issue #310] ux_begreper_administrativ_inndeling_term_lovkilde (issue #203 pkt. 2,
            // samme (Term, LovkildeId)-scoping som gruppebegrep) — 'administrativ_inndeling' er slått inn i
            // 'omrade', som dekkes av ux_begreper_nodebegrep_term_lovkilde over.
        });

        b.Entity<BegrepsforekomstEntitet>(e =>
        {
            e.ToTable("begrepsforekomster", t =>
            {
                t.HasCheckConstraint("ck_begrepsforekomster_status", "status IN ('Venter', 'Godkjent', 'Avvist')");
                t.HasCheckConstraint("ck_begrepsforekomster_konfidens", "konfidens IN ('hoy', 'middels', 'lav', 'krever_oppslag')");
                t.HasCheckConstraint("ck_begrepsforekomster_scope", "scope IN ('hele_dokumentet', 'kapittel', 'paragraf')");
                t.HasCheckConstraint("ck_begrepsforekomster_kildetype",
                    "kildetype IN ('eksplisitt_liste', 'egen_paragraf', 'inline_menes', 'skal_forstas_som', 'copula', " +
                    "'heretter_kalt', 'ekstern_referanse', 'eos_referanse', 'vedleggstabell', 'distribuert')");
                t.HasCheckConstraint("ck_begrepsforekomster_monster_id",
                    "monster_id IN ('M1', 'M2', 'M3', 'M4', 'M5', 'M6', 'M7', 'M8', 'M9', 'M10', 'M11', 'M12', " +
                    "'M13', 'M14', 'M15', 'M16', 'M17')");
            });
            e.HasKey(x => x.Id).HasName("begrepsforekomster_pkey");
            e.Property(x => x.RettskildeId).HasColumnName("rettskilde_id");
            e.Property(x => x.NodeEid).HasColumnName("node_eid");
            e.Property(x => x.StartOffset).HasColumnName("start_offset");
            e.Property(x => x.EndOffset).HasColumnName("end_offset");
            e.Property(x => x.Begrep).HasColumnName("begrep");
            e.Property(x => x.BegrepOriginal).HasColumnName("begrep_original");
            e.Property(x => x.Definisjon).HasColumnName("definisjon");
            e.Property(x => x.Kildetype).HasColumnName("kildetype");
            e.Property(x => x.MonsterId).HasColumnName("monster_id");
            e.Property(x => x.Konfidens).HasColumnName("konfidens");
            e.Property(x => x.Scope).HasColumnName("scope");
            e.Property(x => x.ScopeRefEid).HasColumnName("scope_ref_eid");
            e.Property(x => x.HenvisningsMaal).HasColumnName("henvisnings_maal");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("Venter");
            e.Property(x => x.BegrepId).HasColumnName("begrep_id");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.BehandletAv).HasColumnName("behandlet_av");
            e.Property(x => x.BehandletTidspunkt).HasColumnName("behandlet_tidspunkt");

            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.RettskildeId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<BegrepEntitet>().WithMany().HasForeignKey(x => x.BegrepId);
            e.HasIndex(x => x.RettskildeId).HasDatabaseName("ix_begrepsforekomster_rettskilde");
            e.HasIndex(x => x.Begrep).HasDatabaseName("ix_begrepsforekomster_begrep");
            // Idempotens ved gjentatt sveip (docs/24 §4, siste punkt — flagget som nødvendig, ikke bygget
            // av spesifikasjonen selv) — samme (RettskildeId, NodeEid, START-posisjon) -mønster som
            // ux_virksomhet_kandidater_virksomhet_node_start/ux_navnekandidater_rettskilde_node_start,
            // uansett status.
            e.HasIndex(x => new { x.RettskildeId, x.NodeEid, x.StartOffset }).IsUnique()
                .HasDatabaseName("ux_begrepsforekomster_rettskilde_node_start");
        });

        b.Entity<BegrepsrelasjonEntitet>(e =>
        {
            e.ToTable("begrepsrelasjoner", t =>
            {
                t.HasCheckConstraint("ck_begrepsrelasjoner_type", "relasjonstype IN ('avhenger_av', 'utelukker', 'unntak_fra')");
                // Nøyaktig én av til_forekomst_id/til_term_fritekst (docs/24 §2.2/§1.5) — samme
                // "aldri stol på DB-constrainten alene" -linje som ck_tjenesteavhengigheter_ett_mal.
                t.HasCheckConstraint("ck_begrepsrelasjoner_ett_mal",
                    "(til_forekomst_id IS NOT NULL AND til_term_fritekst IS NULL) OR " +
                    "(til_forekomst_id IS NULL AND til_term_fritekst IS NOT NULL)");
            });
            e.HasKey(x => x.Id).HasName("begrepsrelasjoner_pkey");
            e.Property(x => x.FraForekomstId).HasColumnName("fra_forekomst_id");
            e.Property(x => x.TilForekomstId).HasColumnName("til_forekomst_id");
            e.Property(x => x.TilTermFritekst).HasColumnName("til_term_fritekst");
            e.Property(x => x.Relasjonstype).HasColumnName("relasjonstype");
            e.Property(x => x.TilReferanseEid).HasColumnName("til_referanse_eid");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);

            e.HasOne<BegrepsforekomstEntitet>().WithMany().HasForeignKey(x => x.FraForekomstId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<BegrepsforekomstEntitet>().WithMany().HasForeignKey(x => x.TilForekomstId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.FraForekomstId).HasDatabaseName("ix_begrepsrelasjoner_fra");
            e.HasIndex(x => x.TilForekomstId).HasDatabaseName("ix_begrepsrelasjoner_til");
        });

        // [Ny, #212, 2026-09-10] Se Entiteter.cs sin klassekommentar for hele resonnementet.
        b.Entity<BegrepDefinisjonRelasjonKandidatEntitet>(e =>
        {
            e.ToTable("begrep_definisjon_relasjon_kandidater", t =>
            {
                t.HasCheckConstraint("ck_begrep_def_rel_kandidater_status", "status IN ('Venter', 'Godkjent', 'Avvist')");
                // Et par kan ikke relatere en forekomst til seg selv — samme "sirkel er alltid en
                // registreringsfeil" -holdning som ck_gruppe_medlemskap_ikke_selv.
                t.HasCheckConstraint("ck_begrep_def_rel_kandidater_ikke_selv", "fra_forekomst_id <> til_forekomst_id");
            });
            e.HasKey(x => x.Id).HasName("begrep_definisjon_relasjon_kandidater_pkey");
            e.Property(x => x.FraForekomstId).HasColumnName("fra_forekomst_id");
            e.Property(x => x.TilForekomstId).HasColumnName("til_forekomst_id");
            e.Property(x => x.NormalisertDefinisjon).HasColumnName("normalisert_definisjon");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("Venter");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.BehandletAv).HasColumnName("behandlet_av");
            e.Property(x => x.BehandletTidspunkt).HasColumnName("behandlet_tidspunkt");

            e.HasOne<BegrepsforekomstEntitet>().WithMany().HasForeignKey(x => x.FraForekomstId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<BegrepsforekomstEntitet>().WithMany().HasForeignKey(x => x.TilForekomstId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.TilForekomstId).HasDatabaseName("ix_begrep_def_rel_kandidater_til");
            // Idempotens (AC4 — «et nytt sveip lager ikke dubletter»): paret canonicaliseres i tjenesten
            // (FraForekomstId < TilForekomstId) FØR innsetting, så denne enkle, ikke-kommutative
            // unik-indeksen er nok — se OpprettEllerFinnKandidatAsync.
            e.HasIndex(x => new { x.FraForekomstId, x.TilForekomstId }).IsUnique()
                .HasDatabaseName("ux_begrep_def_rel_kandidater_par");
        });

        b.Entity<BegrepDefinisjonRelasjonEntitet>(e =>
        {
            e.ToTable("begrep_definisjon_relasjoner", t =>
            {
                t.HasCheckConstraint("ck_begrep_def_relasjoner_kilde", "kilde IN ('sveip', 'manuell')");
                t.HasCheckConstraint("ck_begrep_def_relasjoner_ikke_selv", "fra_begrep_id <> til_begrep_id");
            });
            e.HasKey(x => x.Id).HasName("begrep_definisjon_relasjoner_pkey");
            e.Property(x => x.FraBegrepId).HasColumnName("fra_begrep_id");
            e.Property(x => x.TilBegrepId).HasColumnName("til_begrep_id");
            e.Property(x => x.Kilde).HasColumnName("kilde");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);

            e.HasOne<BegrepEntitet>().WithMany().HasForeignKey(x => x.FraBegrepId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<BegrepEntitet>().WithMany().HasForeignKey(x => x.TilBegrepId).OnDelete(DeleteBehavior.Cascade);
            // Symmetrisk lagret som to rader (Fra=A,Til=B) og (Fra=B,Til=A) — se klassekommentaren. Denne
            // indeksen fanger dubletter PER RETNING; GodkjennAsync sjekker begge retninger før innsetting.
            e.HasIndex(x => new { x.FraBegrepId, x.TilBegrepId }).IsUnique()
                .HasDatabaseName("ux_begrep_def_relasjoner_fra_til");
        });

        b.Entity<KodelisteEntitet>(e =>
        {
            e.ToTable("kodelister", t => t.HasCheckConstraint(
                "ck_kodelister_type", "type IN ('juridisk', 'teknisk', 'ekstern-referanse')"));
            e.HasKey(x => x.Id).HasName("kodelister_pkey");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.Kode).HasColumnName("kode");
            e.Property(x => x.Navn).HasColumnName("navn");
            e.Property(x => x.Type).HasColumnName("type");
            e.Property(x => x.JuridiskGrunnlagEid).HasColumnName("juridisk_grunnlag_eid");
            e.Property(x => x.EksternKildeUri).HasColumnName("ekstern_kilde_uri");
            e.Property(x => x.EksternKildeVersjon).HasColumnName("ekstern_kilde_versjon");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("utkast");
            e.Property(x => x.Versjon).HasColumnName("versjon").HasDefaultValue(1);
            e.Property(x => x.Entitetsstatus).HasColumnName("entitetsstatus").HasDefaultValue("gjeldende");
            e.Property(x => x.ErstatterId).HasColumnName("erstatter_id");
            e.Property(x => x.GyldigFra).HasColumnName("gyldig_fra");
            e.Property(x => x.GyldigTil).HasColumnName("gyldig_til");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.SistEndretAv).HasColumnName("sist_endret_av");
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");

            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId);
            e.HasOne<KodelisteEntitet>().WithMany().HasForeignKey(x => x.ErstatterId);
            e.HasIndex(x => x.Kode).IsUnique().HasDatabaseName("ux_kodelister_kode")
                .HasFilter("entitetsstatus = 'gjeldende'");
        });

        // [Ny, barnehagedemoen PR 2, docs/17 §12] Tjenestens premisser: strukturkanter i rollene ansvarlig, klageinstans og deltaker.
        b.Entity<TjenestePremissEntitet>(e =>
        {
            e.ToTable("tjeneste_premisser", t => t.HasCheckConstraint("ck_tjeneste_premisser_rolle", "rolle IN ('ansvarlig', 'klageinstans', 'deltaker')"));
            e.HasKey(x => x.Id).HasName("tjeneste_premisser_pkey");
            e.Property(x => x.TjenesteId).HasColumnName("tjeneste_id");
            e.Property(x => x.StrukturkantId).HasColumnName("strukturkant_id");
            e.Property(x => x.Rolle).HasColumnName("rolle");
            e.Property(x => x.Rekkefolge).HasColumnName("rekkefolge");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.HasOne<TjenesteEntitet>().WithMany().HasForeignKey(x => x.TjenesteId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<StrukturkantEntitet>().WithMany().HasForeignKey(x => x.StrukturkantId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.TjenesteId, x.StrukturkantId, x.Rolle }).IsUnique().HasDatabaseName("ux_tjeneste_premisser");
            e.HasIndex(x => x.StrukturkantId).HasDatabaseName("ix_tjeneste_premisser_kant");
        });

        // [Ny, barnehagedemoen PR 3b] Forslag om at et kommunalt skjema hører til en mastertjeneste.
        b.Entity<HandlingMasterforslagEntitet>(e =>
        {
            // [Endret, skjemarunden, docs/41 §5] «Erstattet»: maskinen har erstattet forslaget med en direkte kobling (målt over terskelen), eller
            // trukket det fordi regelen ikke lenger gir det. BehandletAv er null. Bare et menneske godkjenner eller avviser.
            e.ToTable("handling_masterforslag", t => t.HasCheckConstraint("ck_handling_masterforslag_status",
                "status IN ('Venter', 'Godkjent', 'Avvist', 'Erstattet')"));
            e.HasKey(x => x.Id).HasName("handling_masterforslag_pkey");
            e.Property(x => x.HandlingId).HasColumnName("handling_id");
            e.Property(x => x.MasterTjenesteId).HasColumnName("master_tjeneste_id");
            e.Property(x => x.Regel).HasColumnName("regel");
            e.Property(x => x.Grunnlag).HasColumnName("grunnlag");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("Venter");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.BehandletAv).HasColumnName("behandlet_av");
            e.Property(x => x.BehandletTidspunkt).HasColumnName("behandlet_tidspunkt");
            e.HasOne<HandlingEntitet>().WithMany().HasForeignKey(x => x.HandlingId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<TjenesteEntitet>().WithMany().HasForeignKey(x => x.MasterTjenesteId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.HandlingId, x.MasterTjenesteId }).IsUnique().HasDatabaseName("ux_handling_masterforslag");
            e.HasIndex(x => x.MasterTjenesteId).HasDatabaseName("ix_handling_masterforslag_master");
        });

        // [Ny, oppdraget 2026-12-23 «skjema til aktør og hjemmel», docs/40] Ansvarlig aktør og hjemmel for et høstet skjema, som maskinelt forslag.
        b.Entity<SkjemakoblingEntitet>(e =>
        {
            e.ToTable("skjemakoblinger", t =>
            {
                // [ENDRET, handlingstype-runden 2027-01-02, docs/40 §16] Lagene handlingstype og utfort_av (SkjemaHandlingstypeTjeneste).
                t.HasCheckConstraint("ck_skjemakoblinger_lag", "lag IN ('aktor', 'hjemmel', 'handlingstype', 'utfort_av')");
                t.HasCheckConstraint("ck_skjemakoblinger_utfall",
                    "utfall IN ('aktor', 'klasse', 'hjemmel', 'uten_lovhjemmel', 'handlingstype', 'ikke_handling', 'utfort_av')");
                t.HasCheckConstraint("ck_skjemakoblinger_sikkerhet", "sikkerhet IN ('sikker', 'usikker')");
                t.HasCheckConstraint("ck_skjemakoblinger_godkjenning",
                    "godkjenning IN ('maskinelt_foreslatt', 'manuelt_foreslatt', 'faglig_vurdert', 'godkjent', 'avvist')");
                t.HasCheckConstraint("ck_skjemakoblinger_entitetsstatus", "entitetsstatus IN ('gjeldende', 'foreldet')");
                t.HasCheckConstraint("ck_skjemakoblinger_mal",
                    "(utfall = 'aktor' AND virksomhet_id IS NOT NULL) OR (utfall = 'klasse' AND begrep_id IS NOT NULL) "
                    + "OR (utfall = 'hjemmel' AND rettskilde_id IS NOT NULL AND eid IS NOT NULL) OR utfall = 'uten_lovhjemmel' "
                    + "OR utfall IN ('handlingstype', 'ikke_handling', 'utfort_av')");
            });
            e.HasKey(x => x.Id).HasName("skjemakoblinger_pkey");
            e.Property(x => x.HandlingId).HasColumnName("handling_id");
            e.Property(x => x.EksternKildeId).HasColumnName("ekstern_kilde_id");
            e.Property(x => x.Kildetype).HasColumnName("kildetype");
            e.Property(x => x.Lag).HasColumnName("lag");
            e.Property(x => x.Nokkel).HasColumnName("nokkel");
            e.Property(x => x.Utfall).HasColumnName("utfall");
            e.Property(x => x.Art).HasColumnName("art");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.BegrepId).HasColumnName("begrep_id");
            e.Property(x => x.RettskildeId).HasColumnName("rettskilde_id");
            e.Property(x => x.Eid).HasColumnName("eid");
            e.Property(x => x.StotteKantId).HasColumnName("stotte_kant_id");
            e.Property(x => x.Sikkerhet).HasColumnName("sikkerhet");
            e.Property(x => x.Grunn).HasColumnName("grunn");
            e.Property(x => x.Grunnlag).HasColumnName("grunnlag");
            e.Property(x => x.Konfidens).HasColumnName("konfidens");
            e.Property(x => x.Regel).HasColumnName("regel");
            e.Property(x => x.Godkjenning).HasColumnName("godkjenning").HasDefaultValue("maskinelt_foreslatt");
            e.Property(x => x.OppdagelsesKilde).HasColumnName("oppdagelses_kilde");
            e.Property(x => x.Proveniens).HasColumnName("proveniens");
            e.Property(x => x.Entitetsstatus).HasColumnName("entitetsstatus").HasDefaultValue("gjeldende");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");
            e.HasOne<HandlingEntitet>().WithMany().HasForeignKey(x => x.HandlingId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<EksternKildeEntitet>().WithMany().HasForeignKey(x => x.EksternKildeId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<BegrepEntitet>().WithMany().HasForeignKey(x => x.BegrepId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.RettskildeId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<StrukturkantEntitet>().WithMany().HasForeignKey(x => x.StotteKantId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => new { x.HandlingId, x.Lag, x.Nokkel }).IsUnique().HasDatabaseName("ux_skjemakoblinger");
            e.HasIndex(x => x.Kildetype).HasDatabaseName("ix_skjemakoblinger_kildetype");
            e.HasIndex(x => x.EksternKildeId).HasDatabaseName("ix_skjemakoblinger_ekstern_kilde");
            e.HasIndex(x => x.VirksomhetId).HasDatabaseName("ix_skjemakoblinger_virksomhet");
            e.HasIndex(x => x.RettskildeId).HasDatabaseName("ix_skjemakoblinger_rettskilde");
        });

        // [Ny, kilde 4, docs/40 §10] Andre kildeposter for samme skjema som handlingen (AltinnHandlingImport.cs).
        RegelIde.Data.HandlingKildereferanser.Konfigurer(b, sqlite);

        // [Ny, kommunale mastertjenester 2026-12-24, docs/41] Lovpålagt, pliktart og lokal variasjon på tjenestene, og tabellen tjeneste_avvik.
        KommunemasterTjeneste.Konfigurer(b, sqlite);

        b.Entity<KodelisteKodeEntitet>(e =>
        {
            e.ToTable("kodeliste_koder");
            e.HasKey(x => x.Id).HasName("kodeliste_koder_pkey");
            e.Property(x => x.KodelisteId).HasColumnName("kodeliste_id");
            e.Property(x => x.Kode).HasColumnName("kode");
            e.Property(x => x.Term).HasColumnName("term");
            e.Property(x => x.Definisjon).HasColumnName("definisjon");
            e.Property(x => x.GyldigFra).HasColumnName("gyldig_fra");
            e.Property(x => x.GyldigTil).HasColumnName("gyldig_til");
            e.Property(x => x.ErstattesAvKodeId).HasColumnName("erstattes_av_kode_id");
            e.Property(x => x.KlasseBegrepId).HasColumnName("klasse_begrep_id");
            e.HasOne<BegrepEntitet>().WithMany().HasForeignKey(x => x.KlasseBegrepId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => x.KlasseBegrepId).HasDatabaseName("ix_kodeliste_koder_klasse");

            e.HasOne<KodelisteEntitet>().WithMany(k => k.Koder).HasForeignKey(x => x.KodelisteId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<KodelisteKodeEntitet>().WithMany().HasForeignKey(x => x.ErstattesAvKodeId);
            e.HasIndex(x => new { x.KodelisteId, x.Kode }).IsUnique().HasDatabaseName("ux_kodeliste_koder_kode");
        });

        b.Entity<DatasettEntitet>(e =>
        {
            e.ToTable("datasett");
            e.HasKey(x => x.Id).HasName("datasett_pkey");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.Felt).HasColumnName("felt");
            e.Property(x => x.Prop).HasColumnName("prop");
            e.Property(x => x.Dtype).HasColumnName("dtype");
            e.Property(x => x.Type).HasColumnName("type");
            e.Property(x => x.Kilde).HasColumnName("kilde");
            e.Property(x => x.KodelisteId).HasColumnName("kodeliste_id");
            e.Property(x => x.Grunnlag).HasColumnName("grunnlag");
            e.Property(x => x.Lagring).HasColumnName("lagring");
            e.Property(x => x.Mottakere).HasColumnName("mottakere");
            e.Property(x => x.Bruk).HasColumnName("bruk");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);

            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId);
            e.HasOne<KodelisteEntitet>().WithMany().HasForeignKey(x => x.KodelisteId);
            e.HasIndex(x => x.Prop).HasDatabaseName("ix_datasett_prop");
        });

        b.Entity<DatasettVerdiEntitet>(e =>
        {
            e.ToTable("datasett_verdier");
            e.HasKey(x => x.Id).HasName("datasett_verdier_pkey");
            e.Property(x => x.DatasettId).HasColumnName("datasett_id");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.VerdiJson).HasColumnName("verdi").HasColumnType(jsonKolonne);
            e.Property(x => x.Kilde).HasColumnName("kilde");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);

            e.HasOne<DatasettEntitet>().WithMany().HasForeignKey(x => x.DatasettId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId);
            // To filtrerte unik-indekser i stedet for én komposittindeks: Postgres/SQLite behandler NULL
            // som distinkt i en vanlig unik-indeks, så uten filtrering ville "kun én standardverdi-rad
            // per Datasett" (virksomhet_id IS NULL) aldri faktisk blitt håndhevet.
            e.HasIndex(x => new { x.DatasettId, x.VirksomhetId }).IsUnique()
                .HasDatabaseName("ux_datasett_verdier_datasett_virksomhet").HasFilter("virksomhet_id IS NOT NULL");
            e.HasIndex(x => x.DatasettId).IsUnique()
                .HasDatabaseName("ux_datasett_verdier_standardverdi").HasFilter("virksomhet_id IS NULL");
        });

        b.Entity<VilkarEntitet>(e =>
        {
            e.ToTable("vilkar");
            e.HasKey(x => x.Id).HasName("vilkar_pkey");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.TjenesteId).HasColumnName("tjeneste_id");
            e.Property(x => x.OppdagelsesKilde).HasColumnName("oppdagelses_kilde"); // [Ny, pilot sykt barn]
            e.Property(x => x.Tittel).HasColumnName("tittel");
            e.Property(x => x.Beskrivelse).HasColumnName("beskrivelse");
            e.Property(x => x.GeneriskMal).HasColumnName("generisk_mal");
            e.Property(x => x.Vilkarstype).HasColumnName("vilkarstype");
            e.Property(x => x.GjelderRolle).HasColumnName("gjelder_rolle");
            e.Property(x => x.JuridiskGrunnlagJson).HasColumnName("juridisk_grunnlag").HasColumnType(jsonKolonne).HasDefaultValue("[]");
            e.Property(x => x.BegrepId).HasColumnName("begrep_id");
            e.Property(x => x.Vurderingstype).HasColumnName("vurderingstype");
            e.Property(x => x.ParametreJson).HasColumnName("parametre").HasColumnType(jsonKolonne).HasDefaultValue("{}");
            e.Property(x => x.SkjonnsgrunnlagBegrepId).HasColumnName("skjonnsgrunnlag_begrep_id");
            e.Property(x => x.SkjonnsmomenterJson).HasColumnName("skjonnsmomenter").HasColumnType(jsonKolonne).HasDefaultValue("[]");
            e.Property(x => x.KreverDokumentasjon).HasColumnName("krever_dokumentasjon").HasDefaultValue(false);
            e.Property(x => x.Eskaleringsrolle).HasColumnName("eskaleringsrolle");
            e.Property(x => x.VeiledningTilBruker).HasColumnName("veiledning_til_bruker");
            e.Property(x => x.VeiledningTilSaksbehandler).HasColumnName("veiledning_til_saksbehandler");
            e.Property(x => x.ErFormel).HasColumnName("er_formel").HasDefaultValue(false);
            e.Property(x => x.FormelBeskrivelse).HasColumnName("formel_beskrivelse");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("utkast");
            e.Property(x => x.Versjon).HasColumnName("versjon").HasDefaultValue(1);
            e.Property(x => x.Entitetsstatus).HasColumnName("entitetsstatus").HasDefaultValue("gjeldende");
            e.Property(x => x.ErstatterId).HasColumnName("erstatter_id");
            e.Property(x => x.GyldigFra).HasColumnName("gyldig_fra");
            e.Property(x => x.GyldigTil).HasColumnName("gyldig_til");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.SistEndretAv).HasColumnName("sist_endret_av");
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");

            // [ENDRET, pilot sykt barn] VirksomhetId er nullbar (samlenivå). Cascade beholdes eksplisitt: uten den ville EF endret FK-en til
            // NO ACTION når kolonnen ble nullbar, og sletting av en virksomhet ville feilet på egne vilkår i stedet for å ta dem med.
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<VilkarEntitet>().WithMany().HasForeignKey(x => x.ErstatterId);
            e.HasOne<BegrepEntitet>().WithMany().HasForeignKey(x => x.BegrepId);
            e.HasOne<BegrepEntitet>().WithMany().HasForeignKey(x => x.SkjonnsgrunnlagBegrepId);
            // [Endret, 2026-08-29] Var uspesifisert (Postgres NO ACTION) — samme begrunnelse som
            // Tjeneste.ErstatterId over: TjenesteregisterTjeneste.SlettForslagAsync sin hard-sletting av
            // en ubehandlet forslag-tjeneste ville kastet en ufanget FK-brudd-exception dersom et vilkår
            // fortsatt var koblet til den (f.eks. via "Identifiser vilkår" kjørt før forslaget ble
            // vurdert). SetNull — vilkåret selv er ekte innhold og skal IKKE forsvinne fordi tjenesten
            // det var koblet til ble slettet; det mister bare selve koblingen.
            e.HasOne<TjenesteEntitet>().WithMany().HasForeignKey(x => x.TjenesteId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => x.VirksomhetId).HasDatabaseName("ix_vilkar_virksomhet");
            e.HasIndex(x => x.TjenesteId).HasDatabaseName("ix_vilkar_tjeneste");
            e.HasIndex(x => x.OppdagelsesKilde).HasDatabaseName("ix_vilkar_oppdagelses_kilde"); // [Ny, pilot sykt barn]
        });

        b.Entity<VilkarInputDatasettEntitet>(e =>
        {
            e.ToTable("vilkar_input_datasett");
            e.HasKey(x => x.Id).HasName("vilkar_input_datasett_pkey");
            e.Property(x => x.VilkarId).HasColumnName("vilkar_id");
            e.Property(x => x.DatasettId).HasColumnName("datasett_id");

            e.HasOne<VilkarEntitet>().WithMany().HasForeignKey(x => x.VilkarId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<DatasettEntitet>().WithMany().HasForeignKey(x => x.DatasettId);
            e.HasIndex(x => new { x.VilkarId, x.DatasettId }).IsUnique().HasDatabaseName("ux_vilkar_input_datasett");
        });

        b.Entity<RegelnodeEntitet>(e =>
        {
            e.ToTable("regelnoder", t => t.HasCheckConstraint(
                "ck_regelnoder_barn_operator", "barn_operator IN ('OG', 'ELLER', 'IKKE')"));
            e.HasKey(x => x.Id).HasName("regelnoder_pkey");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.Tittel).HasColumnName("tittel");
            e.Property(x => x.Beskrivelse).HasColumnName("beskrivelse");
            e.Property(x => x.GeneriskMal).HasColumnName("generisk_mal");
            e.Property(x => x.BarnOperator).HasColumnName("barn_operator");
            e.Property(x => x.UtdataNavn).HasColumnName("utdata_navn");
            e.Property(x => x.UtdataType).HasColumnName("utdata_type");
            e.Property(x => x.ErRotnode).HasColumnName("er_rotnode").HasDefaultValue(false);
            e.Property(x => x.JuridiskGrunnlagJson).HasColumnName("juridisk_grunnlag").HasColumnType(jsonKolonne).HasDefaultValue("[]");
            e.Property(x => x.InnvilgelseTekst).HasColumnName("innvilgelse_tekst");
            e.Property(x => x.AvslagTekst).HasColumnName("avslag_tekst");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("utkast");
            e.Property(x => x.Versjon).HasColumnName("versjon").HasDefaultValue(1);
            e.Property(x => x.Entitetsstatus).HasColumnName("entitetsstatus").HasDefaultValue("gjeldende");
            e.Property(x => x.ErstatterId).HasColumnName("erstatter_id");
            e.Property(x => x.GyldigFra).HasColumnName("gyldig_fra");
            e.Property(x => x.GyldigTil).HasColumnName("gyldig_til");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.SistEndretAv).HasColumnName("sist_endret_av");
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");

            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId);
            e.HasOne<RegelnodeEntitet>().WithMany().HasForeignKey(x => x.ErstatterId);
            e.HasIndex(x => x.VirksomhetId).HasDatabaseName("ix_regelnoder_virksomhet");
        });

        b.Entity<RegelnodeBarnEntitet>(e =>
        {
            e.ToTable("regelnode_barn", t => t.HasCheckConstraint(
                "ck_regelnode_barn_type", "barn_type IN ('vilkar', 'regelnode')"));
            e.HasKey(x => x.Id).HasName("regelnode_barn_pkey");
            e.Property(x => x.RegelnodeId).HasColumnName("regelnode_id");
            e.Property(x => x.BarnType).HasColumnName("barn_type");
            e.Property(x => x.BarnId).HasColumnName("barn_id");
            e.Property(x => x.Rekkefolge).HasColumnName("rekkefolge").HasDefaultValue(0);

            e.HasOne<RegelnodeEntitet>().WithMany().HasForeignKey(x => x.RegelnodeId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.RegelnodeId, x.BarnType, x.BarnId }).IsUnique().HasDatabaseName("ux_regelnode_barn");
        });

        b.Entity<UnntakEntitet>(e =>
        {
            e.ToTable("unntak", t => t.HasCheckConstraint(
                "ck_unntak_betingelse_type", "betingelse_type IN ('vilkar', 'regelnode')"));
            e.HasKey(x => x.Id).HasName("unntak_pkey");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.Tittel).HasColumnName("tittel");
            e.Property(x => x.Beskrivelse).HasColumnName("beskrivelse");
            e.Property(x => x.GjelderRegelId).HasColumnName("gjelder_regel_id");
            e.Property(x => x.BetingelseType).HasColumnName("betingelse_type");
            e.Property(x => x.BetingelseId).HasColumnName("betingelse_id");
            e.Property(x => x.JuridiskGrunnlagJson).HasColumnName("juridisk_grunnlag").HasColumnType(jsonKolonne).HasDefaultValue("[]");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("utkast");
            e.Property(x => x.Versjon).HasColumnName("versjon").HasDefaultValue(1);
            e.Property(x => x.Entitetsstatus).HasColumnName("entitetsstatus").HasDefaultValue("gjeldende");
            e.Property(x => x.ErstatterId).HasColumnName("erstatter_id");
            e.Property(x => x.GyldigFra).HasColumnName("gyldig_fra");
            e.Property(x => x.GyldigTil).HasColumnName("gyldig_til");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.SistEndretAv).HasColumnName("sist_endret_av");
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");

            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId);
            e.HasOne<UnntakEntitet>().WithMany().HasForeignKey(x => x.ErstatterId);
            e.HasOne<RegelnodeEntitet>().WithMany().HasForeignKey(x => x.GjelderRegelId);
            e.HasIndex(x => x.VirksomhetId).HasDatabaseName("ix_unntak_virksomhet");
            e.HasIndex(x => x.GjelderRegelId).HasDatabaseName("ix_unntak_gjelder_regel");
        });

        b.Entity<VilkarstreKommentarEntitet>(e =>
        {
            e.ToTable("vilkarstre_kommentarer", t => t.HasCheckConstraint(
                "ck_vilkarstre_kommentarer_mal_type", "mal_type IN ('vilkar', 'regelnode', 'unntak')"));
            e.HasKey(x => x.Id).HasName("vilkarstre_kommentarer_pkey");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.MalType).HasColumnName("mal_type");
            e.Property(x => x.MalId).HasColumnName("mal_id");
            e.Property(x => x.Dokumenttype).HasColumnName("dokumenttype");
            e.Property(x => x.TekstHtml).HasColumnName("tekst_html");
            e.Property(x => x.Rekkefolge).HasColumnName("rekkefolge").HasDefaultValue(0);
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.SistEndretAv).HasColumnName("sist_endret_av");
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");

            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId);
            e.HasIndex(x => new { x.MalType, x.MalId }).HasDatabaseName("ix_vilkarstre_kommentarer_mal");
        });

        b.Entity<KunnskapsbibliotekLenkeEntitet>(e =>
        {
            e.ToTable("kunnskapsbibliotek_lenker");
            e.HasKey(x => x.Id).HasName("kunnskapsbibliotek_lenker_pkey");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.Url).HasColumnName("url");
            e.Property(x => x.Beskrivelse).HasColumnName("beskrivelse");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);

            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.VirksomhetId).HasDatabaseName("ix_kunnskapsbibliotek_lenker_virksomhet");
        });

        b.Entity<KunnskapsbibliotekFilEntitet>(e =>
        {
            e.ToTable("kunnskapsbibliotek_filer");
            e.HasKey(x => x.Id).HasName("kunnskapsbibliotek_filer_pkey");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.Filnavn).HasColumnName("filnavn");
            e.Property(x => x.Tittel).HasColumnName("tittel");
            e.Property(x => x.Filtype).HasColumnName("filtype");
            e.Property(x => x.Innhold).HasColumnName("innhold");
            e.Property(x => x.UtvunnetTekst).HasColumnName("utvunnet_tekst");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);

            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.VirksomhetId).HasDatabaseName("ix_kunnskapsbibliotek_filer_virksomhet");
        });

        b.Entity<LovdataKatalogOppforingEntitet>(e =>
        {
            e.ToTable("lovdata_katalog_oppforinger");
            e.HasKey(x => x.Datokode).HasName("lovdata_katalog_oppforinger_pkey");
            e.Property(x => x.Datokode).HasColumnName("datokode");
            e.Property(x => x.Tittel).HasColumnName("tittel");
            e.Property(x => x.Type).HasColumnName("type");
            e.Property(x => x.SistOppdatert).HasColumnName("sist_oppdatert");

            e.HasIndex(x => x.SistOppdatert).HasDatabaseName("ix_lovdata_katalog_oppforinger_sist_oppdatert");
        });

        b.Entity<LovdataImportstatusEntitet>(e =>
        {
            e.ToTable("lovdata_importstatus");
            e.HasKey(x => x.Datokode).HasName("lovdata_importstatus_pkey");
            e.Property(x => x.Datokode).HasColumnName("datokode");
            e.Property(x => x.Type).HasColumnName("type");
            e.Property(x => x.Tittel).HasColumnName("tittel");
            e.Property(x => x.Eli).HasColumnName("eli");
            e.Property(x => x.Importert).HasColumnName("importert");
            e.Property(x => x.RettskildeId).HasColumnName("rettskilde_id");
            e.Property(x => x.Feilmelding).HasColumnName("feilmelding");
            e.Property(x => x.SistForsoktTidspunkt).HasColumnName("sist_forsokt_tidspunkt");

            // Hovedbruken (docs/13-backlog.md §6): "vis meg alt som IKKE er importert" — filtrert indeks
            // siden det er akkurat den delmengden (i dag ~93 % av korpuset) som faktisk søkes i for triage.
            e.HasIndex(x => x.Importert).HasDatabaseName("ix_lovdata_importstatus_importert");
        });

        // [Ny, feillogg-runden, 2026-09-10, issue #201 del A] Se LovdataImportstatusHistorikkEntitet for
        // hvorfor denne finnes VED SIDEN AV lovdata_importstatus (upsert vs. historikk).
        b.Entity<LovdataImportstatusHistorikkEntitet>(e =>
        {
            e.ToTable("lovdata_importstatus_historikk");
            e.HasKey(x => x.Id).HasName("lovdata_importstatus_historikk_pkey");
            e.Property(x => x.KjoringId).HasColumnName("kjoring_id");
            e.Property(x => x.Datokode).HasColumnName("datokode");
            e.Property(x => x.Type).HasColumnName("type");
            e.Property(x => x.Tittel).HasColumnName("tittel");
            e.Property(x => x.Eli).HasColumnName("eli");
            e.Property(x => x.Feilmelding).HasColumnName("feilmelding");
            e.Property(x => x.ForsoktTidspunkt).HasColumnName("forsokt_tidspunkt");

            // Kaskade: en historikkrad gir ikke mening uten kjøringen den skjedde i -- samme begrunnelse
            // som de andre kjøring-eide radene i denne modellen (RettskildeNoder mot Rettskilder m.fl.).
            e.HasOne<LovdataResynkKjoringEntitet>().WithMany()
                .HasForeignKey(x => x.KjoringId).OnDelete(DeleteBehavior.Cascade);

            // Hovedbruken (GET .../{kjoringId}/feilede-dokumenter): alle rader for ÉN kjøring.
            e.HasIndex(x => x.KjoringId).HasDatabaseName("ix_lovdata_importstatus_historikk_kjoring_id");
        });

        b.Entity<LovdataResynkKjoringEntitet>(e =>
        {
            e.ToTable("lovdata_resynk_kjoringer");
            e.HasKey(x => x.Id).HasName("lovdata_resynk_kjoringer_pkey");
            e.Property(x => x.Utlost).HasColumnName("utlost");
            e.Property(x => x.UtlostAvBruker).HasColumnName("utlost_av_bruker");
            e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.StartetTidspunkt).HasColumnName("startet_tidspunkt");
            e.Property(x => x.FullfortTidspunkt).HasColumnName("fullfort_tidspunkt");
            e.Property(x => x.Nye).HasColumnName("nye");
            e.Property(x => x.NyeVersjoner).HasColumnName("nye_versjoner");
            e.Property(x => x.Uendret).HasColumnName("uendret");
            e.Property(x => x.Feilet).HasColumnName("feilet");
            e.Property(x => x.TotaltBehandlet).HasColumnName("totalt_behandlet");
            e.Property(x => x.Feilmelding).HasColumnName("feilmelding");
            // [Ny, aksjonskrok-runden, 2026-09-10, issue #201 del B] Se LovdataResynkKjoringEntitet.NyeRettskildeIder-
            // kommentaren for hele resonnementet (bekreftelsessteg FØR sveip, Johanns beslutning).
            e.Property(x => x.NyeRettskildeIder).HasColumnName("nye_rettskilde_ider");
            e.Property(x => x.NyeKilderSveipUtfortTidspunkt).HasColumnName("nye_kilder_sveip_utfort_tidspunkt");
            e.Property(x => x.NyeKilderSveipUtfortAv).HasColumnName("nye_kilder_sveip_utfort_av");

            // Historikklisten (GET /api/administrasjon/lovdata-resynk) sorterer alltid nyeste først --
            // og ErKjoringPagaendeAsync/SisteKjoringAsync filtrerer på Status ved hver planlagt-sjekk
            // (hver time, se LovdataResynkPlanleggerBakgrunnstjeneste) og ved hver manuell trigger.
            e.HasIndex(x => x.StartetTidspunkt).HasDatabaseName("ix_lovdata_resynk_kjoringer_startet_tidspunkt");
            e.HasIndex(x => x.Status).HasDatabaseName("ix_lovdata_resynk_kjoringer_status");
        });

        b.Entity<LovdataResynkInnstillingEntitet>(e =>
        {
            e.ToTable("lovdata_resynk_innstilling");
            e.HasKey(x => x.Id).HasName("lovdata_resynk_innstilling_pkey");
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever(); // singleton-rad, alltid Id=1 -- se klassekommentaren
            e.Property(x => x.IntervallTimer).HasColumnName("intervall_timer");
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");
            e.Property(x => x.SistEndretAv).HasColumnName("sist_endret_av");
        });

        b.Entity<EksternKildeEntitet>(e =>
        {
            e.ToTable("eksterne_kilder");
            e.HasKey(x => x.Id).HasName("eksterne_kilder_pkey");
            e.Property(x => x.Kildetype).HasColumnName("kildetype");
            e.Property(x => x.EksternId).HasColumnName("ekstern_id");
            e.Property(x => x.RaaJson).HasColumnName("raa_json").HasColumnType(jsonKolonne);
            e.Property(x => x.InnholdsHash).HasColumnName("innholds_hash");
            e.Property(x => x.HentetTidspunkt).HasColumnName("hentet_tidspunkt");

            // Idempotens-nøkkelen re-høsting matcher på — se EksternKildeEntitet punkt (a)/(c).
            e.HasIndex(x => new { x.Kildetype, x.EksternId }).IsUnique().HasDatabaseName("ux_eksterne_kilder_kildetype_ekstern_id");
            e.HasIndex(x => x.Kildetype).HasDatabaseName("ix_eksterne_kilder_kildetype");
        });

        // ---------- Punkt 8 (avklaringsrunde 2026-08-13): NettsideDokumentEntitet er fjernet — en ----------
        // ---------- nettside ER nå en ordinær RettskildeEntitet (Kildetype="Brukerveiledning"). ----------

        b.Entity<NettsideStiEntitet>(e =>
        {
            e.ToTable("nettside_stier", t => t.HasCheckConstraint(
                "ck_nettside_stier_stitype", "sti_type IN ('tematisk', 'organisatorisk')"));
            e.HasKey(x => x.Id).HasName("nettside_stier_pkey");
            e.Property(x => x.RettskildeId).HasColumnName("rettskilde_id");
            e.Property(x => x.Sti).HasColumnName("sti");
            e.Property(x => x.StiType).HasColumnName("sti_type");

            e.HasOne<RettskildeEntitet>().WithMany(r => r.Stier)
                .HasForeignKey(x => x.RettskildeId).OnDelete(DeleteBehavior.Cascade);

            // §3.4: samme nettside kan ha FLERE stier, men IKKE den samme stien registrert to ganger.
            e.HasIndex(x => new { x.RettskildeId, x.StiType, x.Sti }).IsUnique()
                .HasDatabaseName("ux_nettside_stier_rettskilde_type_sti");
        });

        b.Entity<NettsideLenkeEntitet>(e =>
        {
            e.ToTable("nettside_lenker", t => t.HasCheckConstraint(
                "ck_nettside_lenker_type", "type IN ('lenker_til', 'lovdatalenke')"));
            e.HasKey(x => x.Id).HasName("nettside_lenker_pkey");
            e.Property(x => x.FraNodeId).HasColumnName("fra_node_id");
            e.Property(x => x.Type).HasColumnName("type");
            e.Property(x => x.RaaHref).HasColumnName("raa_href");
            e.Property(x => x.AnkerTekst).HasColumnName("anker_tekst");
            e.Property(x => x.TilEidKandidat).HasColumnName("til_eid_kandidat");
            e.Property(x => x.TilRettskildeId).HasColumnName("til_rettskilde_id");

            e.HasOne<RettskildeNodeEntitet>().WithMany()
                .HasForeignKey(x => x.FraNodeId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany()
                .HasForeignKey(x => x.TilRettskildeId);

            e.HasIndex(x => new { x.FraNodeId, x.RaaHref }).HasDatabaseName("ix_nettside_lenker_fra_href");
            e.HasIndex(x => x.TilRettskildeId).HasDatabaseName("ix_nettside_lenker_til_rettskilde");
        });

        // [Ny, issue #249, 2026-09-10] Varig register over feil funnet i selve KILDEN — se
        // KildefeilEntitet for hele resonnementet (Alternativ B, besluttet med Johann 2026-09-10).
        b.Entity<KildefeilEntitet>(e =>
        {
            // [ENDRET, #429 PR 4] 'Avvist': et menneske har funnet at raden ikke er en kildefeil, og hvem, når og hvorfor er påkrevd.
            e.ToTable("kildefeil", t =>
            {
                t.HasCheckConstraint("ck_kildefeil_status", "status IN ('Ny', 'Kjent', 'Rettet-hos-oss', 'Venter-på-Lovdata', 'Avvist')");
                t.HasCheckConstraint("ck_kildefeil_avvist",
                    "status <> 'Avvist' OR (status_endret_av IS NOT NULL AND status_endret_tidspunkt IS NOT NULL AND statusbegrunnelse IS NOT NULL)");
            });
            e.HasKey(x => x.Id).HasName("kildefeil_pkey");
            e.Property(x => x.RettskildeId).HasColumnName("rettskilde_id");
            e.Property(x => x.RettskildeEid).HasColumnName("rettskilde_eid");
            e.Property(x => x.Type).HasColumnName("type");
            e.Property(x => x.Beskrivelse).HasColumnName("beskrivelse");
            e.Property(x => x.FunnetAvMekanisme).HasColumnName("funnet_av_mekanisme");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("Ny");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.StatusEndretAv).HasColumnName("status_endret_av");
            e.Property(x => x.StatusEndretTidspunkt).HasColumnName("status_endret_tidspunkt");
            e.Property(x => x.Statusbegrunnelse).HasColumnName("statusbegrunnelse");

            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.RettskildeId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.RettskildeId).HasDatabaseName("ix_kildefeil_rettskilde");
            e.HasIndex(x => x.Status).HasDatabaseName("ix_kildefeil_status");

            // Idempotens-nøkkelen KildefeilTjeneste.OpprettEllerFinnAsync matcher på — samme
            // "opprett-eller-finn"-mønster som ux_virksomhet_kandidater_.../ux_navnekandidater_...
            // (se de indeksenes kommentarer). MERK: Postgres behandler NULL != NULL, så to rader med
            // samme (RettskildeId, Type, FunnetAvMekanisme) og BEGGE RettskildeEid=NULL (dokumentnivå-
            // funn) dedupliseres IKKE av denne indeksen alene — KildefeilTjeneste.OpprettEllerFinnAsync
            // sjekker derfor eksplisitt i APPLIKASJONEN før insert, ikke kun via denne indeksen (samme
            // "databasen er siste skanse, ikke eneste vakt"-mønster som resten av kø-tabellene).
            e.HasIndex(x => new { x.RettskildeId, x.RettskildeEid, x.Type, x.FunnetAvMekanisme }).IsUnique()
                .HasDatabaseName("ux_kildefeil_rettskilde_eid_type_mekanisme");
        });

        // [Ny, issue #429 «Funn til vurdering», Johanns avgjørelser 2026-10-29/30] Se Funn for vokabularene og FunnEntitet for
        // øyeblikksbildet. CHECK-ene håndhever statusflyten: hvem og når for hver tilstand, og at det publiserte innholdet bare
        // finnes når funnet er godkjent for publisering.
        b.Entity<FunnEntitet>(e =>
        {
            e.ToTable("funn", t =>
            {
                // [ENDRET, #472 PR 2] 'hjemmel_opphevet' (Funn.HjemmelOpphevet).
                t.HasCheckConstraint("ck_funn_kategori", "kategori IN ('utgatt_aktor', 'mulig_motstrid', 'uklarhet_hull', 'hjemmel_opphevet')");
                // [ENDRET, #429 PR 4] 'avgiverformel' (UtgattAktorFunnregel.UndertypeAvgiverformel).
                t.HasCheckConstraint("ck_funn_undertype",
                    "undertype IS NULL OR (kategori = 'utgatt_aktor' AND undertype IN ('nedlagt_aktor', 'utgatt_navn', 'avgiverformel')) "
                    + "OR (kategori = 'uklarhet_hull' AND undertype IN ('hull', 'upresis_henvisning', 'publiseringsfeil_kilde')) "
                    // [Ny, #472 PR 2] HjemmelOpphevetFunnregel.Undertyper.
                    // [ENDRET, #503] opphevet_for_nye_tilfeller (gis bare når bryteren RegelIde:Hjemmelsstatus:OpphevetForNyeTilfellerGirFunn er på).
                    + "OR (kategori = 'hjemmel_opphevet' AND undertype IN ('hjemmel_opphevet', 'blandede_hjemler', 'uavklart', 'videreforing_utlopt', 'gjenstandslos', "
                    + "'opphevet_for_nye_tilfeller'))");
                t.HasCheckConstraint("ck_funn_status",
                    "status IN ('oppdaget', 'juristvurdert', 'godkjent_for_publisering', 'forklart_bort')");
                // [ENDRET, #429 PR 3] 'maskinregel': funn som en maskinregel har forklart bort (Funn.Maskinregel).
                t.HasCheckConstraint("ck_funn_vurdert_av_type", "vurdert_av_type IS NULL OR vurdert_av_type IN ('menneske', 'ki_agent', 'maskinregel')");
                // Juristvurdert og godkjent krever hvem, når og hva slags vurdering.
                t.HasCheckConstraint("ck_funn_juristvurdert_hvem",
                    "status NOT IN ('juristvurdert', 'godkjent_for_publisering') "
                    + "OR (juristvurdert_av IS NOT NULL AND juristvurdert_tidspunkt IS NOT NULL AND vurdert_av_type IS NOT NULL AND vurdering IS NOT NULL)");
                t.HasCheckConstraint("ck_funn_forklart_bort",
                    "status <> 'forklart_bort' "
                    + "OR (forklart_bort_begrunnelse IS NOT NULL AND forklart_bort_av IS NOT NULL AND forklart_bort_tidspunkt IS NOT NULL)");
                // [Ny, #429 PR 4] En gjenåpning har alltid hvem, når og hvorfor.
                t.HasCheckConstraint("ck_funn_gjenapnet",
                    "(gjenapnet_tidspunkt IS NULL AND gjenapnet_av IS NULL AND gjenapnet_begrunnelse IS NULL) "
                    + "OR (gjenapnet_tidspunkt IS NOT NULL AND gjenapnet_av IS NOT NULL AND gjenapnet_begrunnelse IS NOT NULL)");
                // [LÅST, #429 AK3] Det publiserte innholdet finnes bare når funnet er godkjent — og da alltid, med hvem og når.
                t.HasCheckConstraint("ck_funn_godkjent",
                    "(status = 'godkjent_for_publisering' AND godkjent_av IS NOT NULL AND godkjent_tidspunkt IS NOT NULL "
                    + "AND godkjent_innhold_json IS NOT NULL AND godkjent_innhold_hash IS NOT NULL) "
                    + "OR (status <> 'godkjent_for_publisering' AND godkjent_innhold_json IS NULL AND godkjent_innhold_hash IS NULL)");
            });
            e.HasKey(x => x.Id).HasName("funn_pkey");
            e.Property(x => x.EksternNokkel).HasColumnName("ekstern_nokkel");
            e.Property(x => x.Kategori).HasColumnName("kategori");
            e.Property(x => x.Undertype).HasColumnName("undertype");
            e.Property(x => x.Tittel).HasColumnName("tittel");
            e.Property(x => x.Beskrivelse).HasColumnName("beskrivelse");
            e.Property(x => x.Vurdering).HasColumnName("vurdering");
            e.Property(x => x.InternMerknad).HasColumnName("intern_merknad");
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue(RegelIde.Data.Funn.Oppdaget);
            e.Property(x => x.OppdagelsesKilde).HasColumnName("oppdagelses_kilde");
            e.Property(x => x.FunnetI).HasColumnName("funnet_i");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.SistEndretAv).HasColumnName("sist_endret_av");
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");
            e.Property(x => x.JuristvurdertAv).HasColumnName("juristvurdert_av");
            e.Property(x => x.JuristvurdertTidspunkt).HasColumnName("juristvurdert_tidspunkt");
            e.Property(x => x.VurdertAvType).HasColumnName("vurdert_av_type");
            e.Property(x => x.ForklartBortBegrunnelse).HasColumnName("forklart_bort_begrunnelse");
            e.Property(x => x.ForklartBortAv).HasColumnName("forklart_bort_av");
            e.Property(x => x.ForklartBortTidspunkt).HasColumnName("forklart_bort_tidspunkt");
            e.Property(x => x.GjenapnetAv).HasColumnName("gjenapnet_av");
            e.Property(x => x.GjenapnetTidspunkt).HasColumnName("gjenapnet_tidspunkt");
            e.Property(x => x.GjenapnetBegrunnelse).HasColumnName("gjenapnet_begrunnelse");
            e.Property(x => x.GodkjentAv).HasColumnName("godkjent_av");
            e.Property(x => x.GodkjentTidspunkt).HasColumnName("godkjent_tidspunkt");
            e.Property(x => x.GodkjentInnholdJson).HasColumnName("godkjent_innhold_json");
            e.Property(x => x.GodkjentInnholdHash).HasColumnName("godkjent_innhold_hash");
            e.Property(x => x.KildeEndretTidspunkt).HasColumnName("kilde_endret_tidspunkt");
            e.HasIndex(x => x.EksternNokkel).IsUnique().HasDatabaseName("ux_funn_ekstern_nokkel");
            e.HasIndex(x => x.Status).HasDatabaseName("ix_funn_status");
            e.HasMany(x => x.Koblinger).WithOne().HasForeignKey(k => k.FunnId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Vurderingspunkter).WithOne().HasForeignKey(v => v.FunnId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<FunnKoblingEntitet>(e =>
        {
            e.ToTable("funn_koblinger", t =>
            {
                t.HasCheckConstraint("ck_funn_koblinger_rolle",
                    "rolle IN ('gjelder_bestemmelse', 'motstridende_bestemmelse', 'berort_aktor', 'navneform', 'etterfolger', 'kilde', 'malvedtak', "
                    + "'opphevende_bestemmelse', 'videreforingsbestemmelse')"); // [ENDRET, #472 PR 2]
                // Nøyaktig ett mål. En bestemmelse har alltid ELI-en; rettskilde_id og node_id er oppslag mot korpuset og kan være NULL.
                t.HasCheckConstraint("ck_funn_koblinger_ett_mal",
                    "(CASE WHEN rettskilde_eli IS NOT NULL THEN 1 ELSE 0 END) + (CASE WHEN virksomhet_id IS NOT NULL THEN 1 ELSE 0 END) "
                    + "+ (CASE WHEN begrep_id IS NOT NULL THEN 1 ELSE 0 END) + (CASE WHEN strukturkant_id IS NOT NULL THEN 1 ELSE 0 END) "
                    + "+ (CASE WHEN kildefeil_id IS NOT NULL THEN 1 ELSE 0 END) + (CASE WHEN ekstern_lenke IS NOT NULL THEN 1 ELSE 0 END) = 1");
                t.HasCheckConstraint("ck_funn_koblinger_rettskilde",
                    "(rettskilde_id IS NULL AND eid IS NULL AND node_id IS NULL) OR rettskilde_eli IS NOT NULL");
                t.HasCheckConstraint("ck_funn_koblinger_node", "node_id IS NULL OR eid IS NOT NULL");
                // Rollen bestemmer hva slags mål koblingen kan ha.
                t.HasCheckConstraint("ck_funn_koblinger_rolle_mal",
                    "(rolle IN ('gjelder_bestemmelse', 'motstridende_bestemmelse', 'opphevende_bestemmelse', 'videreforingsbestemmelse') "
                    + "AND rettskilde_eli IS NOT NULL) "
                    + "OR (rolle = 'berort_aktor' AND virksomhet_id IS NOT NULL) "
                    + "OR (rolle = 'navneform' AND begrep_id IS NOT NULL) "
                    + "OR (rolle = 'etterfolger' AND strukturkant_id IS NOT NULL) "
                    + "OR (rolle = 'kilde' AND (rettskilde_eli IS NOT NULL OR ekstern_lenke IS NOT NULL OR kildefeil_id IS NOT NULL)) "
                    + "OR (rolle = 'malvedtak' AND rettskilde_eli IS NOT NULL)");
                // [Ny, #429 PR 2] Sitatet hører til en bestemmelse med eId, som en tagg.
                t.HasCheckConstraint("ck_funn_koblinger_quote", "quote_exact IS NULL OR eid IS NOT NULL");
            });
            e.HasKey(x => x.Id).HasName("funn_koblinger_pkey");
            e.Property(x => x.FunnId).HasColumnName("funn_id");
            e.Property(x => x.Rolle).HasColumnName("rolle");
            e.Property(x => x.Sortering).HasColumnName("sortering");
            e.Property(x => x.Etikett).HasColumnName("etikett");
            e.Property(x => x.Merknad).HasColumnName("merknad");
            e.Property(x => x.RettskildeEli).HasColumnName("rettskilde_eli");
            e.Property(x => x.RettskildeId).HasColumnName("rettskilde_id");
            e.Property(x => x.Eid).HasColumnName("eid");
            e.Property(x => x.NodeId).HasColumnName("node_id");
            e.Property(x => x.VirksomhetId).HasColumnName("virksomhet_id");
            e.Property(x => x.BegrepId).HasColumnName("begrep_id");
            e.Property(x => x.StrukturkantId).HasColumnName("strukturkant_id");
            e.Property(x => x.KildefeilId).HasColumnName("kildefeil_id");
            e.Property(x => x.EksternLenke).HasColumnName("ekstern_lenke");
            e.Property(x => x.QuoteExact).HasColumnName("quote_exact"); // [Ny, #429 PR 2]
            // SetNull: et funn skal overleve at en rettskildeversjon, en aktør eller en kant forsvinner — koblingen viser da
            // «ikke i korpuset» via etiketten og ELI-en, i stedet for at funnet forsvinner med den.
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.RettskildeId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<RettskildeNodeEntitet>().WithMany().HasForeignKey(x => x.NodeId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.VirksomhetId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<BegrepEntitet>().WithMany().HasForeignKey(x => x.BegrepId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<StrukturkantEntitet>().WithMany().HasForeignKey(x => x.StrukturkantId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<KildefeilEntitet>().WithMany().HasForeignKey(x => x.KildefeilId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => x.FunnId).HasDatabaseName("ix_funn_koblinger_funn");
            e.HasIndex(x => x.RettskildeId).HasDatabaseName("ix_funn_koblinger_rettskilde");
            e.HasIndex(x => x.RettskildeEli).HasDatabaseName("ix_funn_koblinger_rettskilde_eli");
            e.HasIndex(x => x.VirksomhetId).HasDatabaseName("ix_funn_koblinger_virksomhet");
            e.HasIndex(x => x.NodeId).HasDatabaseName("ix_funn_koblinger_node");
        });

        b.Entity<FunnVurderingspunktEntitet>(e =>
        {
            e.ToTable("funn_vurderingspunkter", t =>
            {
                t.HasCheckConstraint("ck_funn_vurderingspunkter_type", "type IN ('bortforklaring_provd', 'vurdering', 'ikke_avgjort')");
                t.HasCheckConstraint("ck_funn_vurderingspunkter_sikkerhet",
                    "sikkerhet IS NULL OR (type = 'vurdering' AND sikkerhet IN ('hoy', 'middels_til_hoy', 'middels', 'lav_til_middels', 'lav'))");
            });
            e.HasKey(x => x.Id).HasName("funn_vurderingspunkter_pkey");
            e.Property(x => x.FunnId).HasColumnName("funn_id");
            e.Property(x => x.Type).HasColumnName("type");
            e.Property(x => x.Sortering).HasColumnName("sortering");
            e.Property(x => x.Overskrift).HasColumnName("overskrift");
            e.Property(x => x.Tekst).HasColumnName("tekst");
            e.Property(x => x.Sikkerhet).HasColumnName("sikkerhet");
            e.HasIndex(x => x.FunnId).HasDatabaseName("ix_funn_vurderingspunkter_funn");
        });

        // [Ny, issue #472 PR 1, Johanns avgjørelser 2026-11-18] Statusen per hjemmelsrad. Avledet: én rad per rad i rettskilde_hjemler, skrevet på
        // nytt av maskinregelen (HjemmelsstatusRegel). Importtabellen røres ikke. CHECK-ene speiler vokabularene i Hjemmelsstatus og sier hvilke
        // felt hver status krever: en oppheving har alltid bevistrinn og sitat, en videreføring alltid sitat og form, en utløpt videreføring en
        // frist, og et erstattet kompetanseledd det som erstatter det.
        b.Entity<HjemmelsstatusEntitet>(e =>
        {
            e.ToTable("hjemmelsstatus", t =>
            {
                // [ENDRET, #504 (a)] ikke_nevnt: en lov i basedOn som hjemmelsteksten ikke nevner.
                t.HasCheckConstraint("ck_hjemmelsstatus_rolle",
                    "rolle IS NULL OR rolle IN ('materiell', 'kompetanseledd', 'overgangsgrunnlag', 'gjenstand', 'ikke_nevnt')");
                // [ENDRET, #503] opphevet_for_nye_tilfeller, med samme krav til bevis som opphevet.
                t.HasCheckConstraint("ck_hjemmelsstatus_status",
                    "status IN ('aktiv', 'opphevet', 'opphevet_bestemmelse', 'viderefort', 'videreforing_utlopt', 'erstattet', 'gjenstandslos', 'ukjent', "
                    + "'opphevet_for_nye_tilfeller')");
                t.HasCheckConstraint("ck_hjemmelsstatus_bevistrinn", "bevistrinn IS NULL OR bevistrinn IN ('E1', 'E1u', 'E2', 'EN_LTI')");
                t.HasCheckConstraint("ck_hjemmelsstatus_oppheving",
                    "status NOT IN ('opphevet', 'viderefort', 'videreforing_utlopt', 'erstattet', 'gjenstandslos', 'opphevet_for_nye_tilfeller') "
                    + "OR (bevistrinn IS NOT NULL AND opphevet_av_sitat IS NOT NULL AND opphevet_av_eid IS NOT NULL)");
                t.HasCheckConstraint("ck_hjemmelsstatus_bevis_sitat", "bevistrinn IS NULL OR opphevet_av_sitat IS NOT NULL");
                t.HasCheckConstraint("ck_hjemmelsstatus_videreforing",
                    "status NOT IN ('viderefort', 'videreforing_utlopt') OR (videreforing_sitat IS NOT NULL AND videreforing_form IS NOT NULL)");
                t.HasCheckConstraint("ck_hjemmelsstatus_utlopt", "status <> 'videreforing_utlopt' OR videreforing_tidsfrist IS NOT NULL");
                t.HasCheckConstraint("ck_hjemmelsstatus_erstattet", "status <> 'erstattet' OR erstattet_av_rettskilde_id IS NOT NULL");
                t.HasCheckConstraint("ck_hjemmelsstatus_form", "videreforing_form IS NULL OR videreforing_form IN ('V1', 'V2', 'V2a', 'V3', 'V4')");
                t.HasCheckConstraint("ck_hjemmelsstatus_dekning",
                    "videreforing_dekning IS NULL OR videreforing_dekning IN ('dekket', 'dokumenttype_ikke_nevnt', 'avgrensning_ikke_kontrollert')");
                t.HasCheckConstraint("ck_hjemmelsstatus_kunnskapsstatus",
                    "kunnskapsstatus IN ('tekstfunn', 'normalisering', 'fortolkning', 'avledet', 'eksternt_dokumentert', 'uavklart', 'omstridt')");
                // Et sitat fra den kunngjorte teksten har ingen node i korpuset.
                t.HasCheckConstraint("ck_hjemmelsstatus_kunngjort", "NOT opphevet_fra_kunngjort OR opphevet_av_node_id IS NULL");
            });
            e.HasKey(x => x.Id).HasName("hjemmelsstatus_pkey");
            e.Property(x => x.RettskildeHjemmelId).HasColumnName("rettskilde_hjemmel_id");
            e.Property(x => x.RettskildeId).HasColumnName("rettskilde_id");
            e.Property(x => x.HjemmelEid).HasColumnName("hjemmel_eid");
            e.Property(x => x.HjemmelEli).HasColumnName("hjemmel_eli");
            e.Property(x => x.MalRettskildeId).HasColumnName("mal_rettskilde_id");
            e.Property(x => x.Rolle).HasColumnName("rolle");
            e.Property(x => x.RolleRegel).HasColumnName("rolle_regel");
            e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.Bevistrinn).HasColumnName("bevistrinn");
            e.Property(x => x.UkjentGrunn).HasColumnName("ukjent_grunn");
            e.Property(x => x.FulgtEli).HasColumnName("fulgt_eli");
            e.Property(x => x.OpphevetAvRettskildeId).HasColumnName("opphevet_av_rettskilde_id");
            e.Property(x => x.OpphevetAvNodeId).HasColumnName("opphevet_av_node_id");
            e.Property(x => x.OpphevetAvEid).HasColumnName("opphevet_av_eid");
            e.Property(x => x.OpphevetAvSitat).HasColumnName("opphevet_av_sitat");
            e.Property(x => x.OpphevetDato).HasColumnName("opphevet_dato");
            e.Property(x => x.OpphevetFraKunngjort).HasColumnName("opphevet_fra_kunngjort");
            e.Property(x => x.VidereforingRettskildeId).HasColumnName("videreforing_rettskilde_id");
            e.Property(x => x.VidereforingNodeId).HasColumnName("videreforing_node_id");
            e.Property(x => x.VidereforingEid).HasColumnName("videreforing_eid");
            e.Property(x => x.VidereforingSitat).HasColumnName("videreforing_sitat");
            e.Property(x => x.VidereforingForm).HasColumnName("videreforing_form");
            e.Property(x => x.VidereforingForbehold).HasColumnName("videreforing_forbehold");
            e.Property(x => x.VidereforingTidsfrist).HasColumnName("videreforing_tidsfrist");
            e.Property(x => x.VidereforingDekning).HasColumnName("videreforing_dekning");
            e.Property(x => x.VidereforingFraKunngjort).HasColumnName("videreforing_fra_kunngjort");
            e.Property(x => x.ErstattetAvRettskildeId).HasColumnName("erstattet_av_rettskilde_id");
            e.Property(x => x.ErstattetAvNodeId).HasColumnName("erstattet_av_node_id");
            e.Property(x => x.ErstattetAvEid).HasColumnName("erstattet_av_eid");
            e.Property(x => x.Premissmangel).HasColumnName("premissmangel");
            e.Property(x => x.Kunnskapsstatus).HasColumnName("kunnskapsstatus");
            e.Property(x => x.Regel).HasColumnName("regel");
            e.Property(x => x.Regelversjon).HasColumnName("regelversjon");
            e.Property(x => x.BeregnetAv).HasColumnName("beregnet_av");
            e.Property(x => x.BeregnetTidspunkt).HasColumnName("beregnet_tidspunkt");
            // Raden følger hjemmelsraden og forskriften (cascade). Kildene den peker på kan forsvinne ved en resynk; da blir pekeren NULL, og
            // eId-en og sitatet står igjen.
            e.HasOne<RettskildeHjemmelEntitet>().WithMany().HasForeignKey(x => x.RettskildeHjemmelId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.RettskildeId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.MalRettskildeId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.OpphevetAvRettskildeId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<RettskildeNodeEntitet>().WithMany().HasForeignKey(x => x.OpphevetAvNodeId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.VidereforingRettskildeId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<RettskildeNodeEntitet>().WithMany().HasForeignKey(x => x.VidereforingNodeId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<RettskildeEntitet>().WithMany().HasForeignKey(x => x.ErstattetAvRettskildeId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<RettskildeNodeEntitet>().WithMany().HasForeignKey(x => x.ErstattetAvNodeId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => x.RettskildeHjemmelId).IsUnique().HasDatabaseName("ux_hjemmelsstatus_rettskilde_hjemmel");
            e.HasIndex(x => x.RettskildeId).HasDatabaseName("ix_hjemmelsstatus_rettskilde");
            e.HasIndex(x => x.MalRettskildeId).HasDatabaseName("ix_hjemmelsstatus_mal_rettskilde");
            e.HasIndex(x => x.Status).HasDatabaseName("ix_hjemmelsstatus_status");
        });
    }
}
