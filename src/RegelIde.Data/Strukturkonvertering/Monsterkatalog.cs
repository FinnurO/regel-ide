using System.Text.RegularExpressions;

namespace RegelIde.Data.Strukturkonvertering;

/// <summary>
/// [Ny, #307 strukturmodell-mønster, 2026-10-07] Mønstrene i <see cref="MonsterStrukturkonverterer"/>.
/// <para>
/// Korpustallene i hvert mønsters <c>Korpusgrunnlag</c> er fra docs/33 §1 (regex-treff i 757 lover +
/// 5110 forskrifter × presisjon ved manuell lesing av 15 tilfeldige treff, 2026-10-07). De er
/// størrelsesordener, og de gjelder FORMULERINGEN, ikke nøyaktig dette uttrykket. Presisjonen DETTE
/// uttrykket faktisk har mot fasiten står i <c>data/fasit/strukturmodell/maling-monster.md</c>.
/// </para>
/// <para>
/// Mønstrene er formulert generelt (ordstilling, verb, ledd), aldri som en bestemt setning fra
/// fasiten — et mønster som bare treffer én kjent setning måler ingenting og er forkastet (se
/// «Forkastede mønstre» i målerapporten).
/// </para>
/// </summary>
internal static class Monsterkatalog
{
    private const RegexOptions Valg = RegexOptions.CultureInvariant;

    // --- Byggeklosser ------------------------------------------------------------------------------
    // Setningsstart: Lovdata markerer tekst som ikke er i kraft med «[».
    private const string Start = @"^\[?";

    // Subjekt først i setningen: stort forbokstav + inntil fem ord, så kort som mulig (lat) — verbet
    // som følger avgrenser det. Aktorfrase.Tolk avviser det som ikke kan være en aktør.
    private const string Subjekt = @"(?<fra>\p{Lu}[\p{L}\-]*(?:\s+\p{L}[\p{L}\-]*){0,5}?)";

    // Samme, men som mål for relasjonen (instruksjon: «X kan ikke instrueres»).
    private const string SubjektTil = @"(?<til>\p{Lu}[\p{L}\-]*(?:\s+\p{L}[\p{L}\-]*){0,5}?)";

    // Modalverb med valgfritt «selv» før («Kommunestyret selv kan») og et valgfritt adverb etter.
    private const string Modal = @"\s+(?:selv\s+)?(?:kan|skal)\s+(?:også\s+|likevel\s+|dessuten\s+)?";

    // Sideordnet verbfrase før kompetanseverbet: «kan fatte enkeltvedtak eller gi forskrift om».
    private const string SideordnetVerb = @"(?:[^.;:]{0,60}?\s+eller\s+)?";

    // Subjekt ETTER modalverbet (omvendt ordstilling: «For konsesjoner … kan departementet gi …»):
    // ett ord, evt. med genitivledd foran og «i statsråd» etter, evt. to sideordnede.
    private const string SubjektOmvendt =
        @"(?<fra>(?:\p{L}+s\s+)?\p{L}[\p{L}\-]*(?:\s+i\s+statsråd)?(?:\s+(?:eller|og)\s+\p{L}[\p{L}\-]*)?)";

    // Aktør etter preposisjon («påklages til klagenemnda», «fastsatt av Kongen i statsråd»,
    // «delegeres til Kommunal- og regionaldepartementet», «oppnevnt av Statens helsetilsyn»).
    private static string Etter(string gruppe) =>
        $@"(?<{gruppe}>(?:\p{{L}}+s\s+)?(?:\p{{L}}+-\s+og\s+)?\p{{L}}[\p{{L}}\-]*(?:\s+i\s+statsråd)?)";

    // Fritt mellomrom innen én setning: alt unntatt setningsslutt. Et punktum som følges av liten
    // bokstav eller siffer er en dato/nummerforkortelse («lov 29. juni 1990 nr. 50 om …»), ikke slutt.
    // [Ny, #307, 2026-10-07] Første versjon brukte [^.;] og bommet derfor på alle delegeringsvedtak
    // som siterer lovens dato — «Kongens myndighet etter lov 13. august 1915 nr. 5 … delegeres til …».
    private const string Fritt = @"(?:[^.;]|\.(?=\s*\(?[\p{Ll}\d]))";

    // [Ny, issue #353] Modalverbet i en plikt, fanget i gruppen «modal» (L14: modaliteten bevares). «plikter å» og «har plikt
    // til å» er «skal». Valgfritt «selv» før og et adverb/«uten hinder av taushetsplikt» etter.
    // [Ny, docs/37 §12.5] Som PliktModal, men uten «kan»: for plikter der «kan» er en adgang (K), ikke en plikt med modalitet kan.
    private const string PliktUtenKan =
        @"\s+(?:selv\s+)?(?<modal>skal|bør|plikter\s+å|har\s+plikt\s+til\s+å)\s+(?:også\s+|dessuten\s+|likevel\s+|uten\s+hinder\s+av\s+(?:lovbestemt\s+)?taushetsplikt,?\s+)?";

    private const string PliktModal =
        @"\s+(?:selv\s+)?(?<modal>skal|kan|bør|plikter\s+å|har\s+plikt\s+til\s+å)\s+(?:også\s+|dessuten\s+|likevel\s+|uten\s+hinder\s+av\s+(?:lovbestemt\s+)?taushetsplikt,?\s+)?";

    // [Ny, issue #353] En motpart/et pliktsubjekt etter «med/til/fra/av»: frasen fram til første grense (tegnsetting, «om», «for
    // å», «når», «dersom», «i samsvar», «jf», «eller med» …). Lengre fraser enn Etter() fordi motparten i en plikt ofte er en
    // beskrivelse («det regionale helseforetaket i helseregionen»); Aktorfrase.Tolk avviser over seks ord og alt med verb.
    private static string Frase(string gruppe) =>
        $@"(?<{gruppe}>[^.;,:()«»]{{1,120}}?)(?=\s+(?:om|for\s+å|før|når|dersom|slik|som|i\s+samsvar|ved|etter|jf|under|innen|til|der|hvor|(?:og|eller)\s+med)\b|\s*[.;,:(]|$)";

    private const string Tall =
        @"(?:\d+|to|tre|fire|fem|seks|sju|syv|åtte|ni|ti|elleve|tolv|tretten|fjorten|femten|seksten|sytten|atten|nitten|tjue)";

    public static IReadOnlyList<Strukturmonster> Bygg() =>
    [
        // ---- K normgivningskompetanse, normform forskrift ([ENDRET, #341] var forskriftskompetanse) ---------------------------------------------------------------
        Regex("forskrift-gi",
            "«X kan gi (nærmere) forskrift(er) om …», «X gir forskrift om …», «kan X gi forskrift …», «X kan fatte enkeltvedtak eller gi forskrift om …».",
            "docs/33 §1: «kan gi forskrift om» 5651 treff, 100 % presisjon.",
            new RegexMonsteroppsett(KreverFra: true, AlleUttrykk: true),
            Start + Subjekt + "(?:" + Modal + SideordnetVerb + @"(?:gi|fastsette)|\s+gir)\s+(?<obj>(?:de\s+)?(?:nærmere\s+|utfyllende\s+)?forskrift(?:er)?\b)",
            @"\b(?:kan|skal)\s+" + SubjektOmvendt + @"\s+(?:også\s+)?(?:gi|fastsette)\s+(?<obj>(?:de\s+)?(?:nærmere\s+|utfyllende\s+)?forskrift(?:er)?\b)",
            // [Ny, #307, 2026-10-07] Bisetning: «Departementet kan gi forskrift om at reguleringsmyndigheten
            // kan gi forskrift om …» — to kompetanser i samme setning, derfor AlleUttrykk.
            @"\bat\s+" + SubjektOmvendt + @"\s+(?:kan|skal)\s+gi\s+(?<obj>(?:nærmere\s+)?forskrift(?:er)?\b)"),

        Regex("forskrift-i-ved",
            "«X kan i/ved forskrift (gi/fastsette/bestemme/stille …)», «X fastsetter ved forskrift …».",
            "docs/33 §1: variant av «kan gi forskrift om» (5651 treff, 100 %); formen er ikke målt separat.",
            new RegexMonsteroppsett(KreverFra: true, AlleUttrykk: true),
            Start + Subjekt + "(?:" + Modal + @"|\s+fastsetter\s+)(?<obj>(?:i|ved)\s+forskrift\b)",
            @"\b(?:kan|skal)\s+" + SubjektOmvendt + @"\s+(?<obj>(?:i|ved)\s+forskrift\b)"),

        Regex("forskrift-naermere-regler",
            "«X kan gi/fastsette (nærmere/utfyllende/de nødvendige) regler/bestemmelser om …», «Nærmere regler om … kan gis av X», «Nærmere regler … kan X gi».",
            "Ikke målt i docs/33 §1. Med fordi lovteksten bruker «gi (nærmere) regler» om forskrift uten å si ordet; presisjonen måles mot fasiten.",
            new RegexMonsteroppsett(KreverFra: true, AlleUttrykk: true),
            Start + Subjekt + "(?:" + Modal + @"(?:gi|fastsette)|\s+(?:gir|fastsetter))\s+(?<obj>(?:de\s+)?(?:nødvendige\s+)?(?:nærmere\s+|utfyllende\s+)?(?:regler|bestemmelser|bestemmelse)\b)",
            @"\b(?:kan|skal)\s+" + SubjektOmvendt + @"\s+(?:gi|fastsette)\s+(?<obj>(?:de\s+)?(?:nødvendige\s+)?(?:nærmere\s+|utfyllende\s+)?(?:regler|bestemmelser)\b)",
            @"(?<obj>(?:Nærmere|Utfyllende)\s+(?:regler|bestemmelser|forskrifter)\b)[^.;]{0,150}?\bgis\s+av\s+" + Etter("fra"),
            @"(?<obj>(?:Nærmere|Utfyllende)\s+(?:regler|bestemmelser)\b)[^.;]{0,150}?\bkan\s+" + SubjektOmvendt + @"\s+gi\b"),

        Regex("forskrift-gitt-av",
            "«forskrift fastsatt av X», «forskrifter gitt av X», «regler gitt av X».",
            "Ikke målt i docs/33 §1 (passiv form av forskriftskompetanse). Krever at aktøren står i setningen.",
            new RegexMonsteroppsett(KreverFra: true),
            @"\b(?<obj>forskrift|forskrifter|regler)\s+(?:gitt|fastsatt)\s+av\s+" + Etter("fra")),

        // ---- K vedtakskompetanse ------------------------------------------------------------------
        Regex("vedtak-treffe",
            "«X kan/skal treffe/fatte (enkelt)vedtak …», «X treffer vedtak …», «X kan ved/i enkeltvedtak …», og omvendt ordstilling.",
            "docs/33 §1: «treffer vedtak / avgjøres av» 1465 treff, 73 % presisjon.",
            new RegexMonsteroppsett(KreverFra: true, AlleUttrykk: true),
            Start + Subjekt + "(?:" + Modal + SideordnetVerb + @"(?:treffe|fatte)|\s+(?:treffer|fatter))\s+(?<obj>(?:enkelt)?vedtak\b|avgjørelse\b)",
            Start + Subjekt + Modal + @"(?<obj>(?:ved|i)\s+enkeltvedtak\b)",
            @"\b(?:kan|skal)\s+" + SubjektOmvendt + @"\s+(?:også\s+)?(?:treffe|fatte)\s+(?<obj>(?:enkelt)?vedtak\b)",
            @"\b(?:kan|skal)\s+" + SubjektOmvendt + @"\s+(?<obj>(?:ved|i)\s+enkeltvedtak\b)"),

        Regex("vedtak-avgjores-av",
            "«(Vedtak/avgjørelse om …) treffes/fattes/avgjøres/besluttes/vedtas av X». Objektet er det som står foran verbet.",
            "docs/33 §1: «treffer vedtak / avgjøres av» 1465 treff, 73 %. Krever at aktøren står i setningen — «av» uten aktør er ikke et kompetanseutsagn.",
            new RegexMonsteroppsett(KreverFra: true, ObjektForan: true),
            // Opptil fire ord mellom verb og «av» («treffes den ved uenighet av …»), men ikke passivens
            // eget objekt: «det treffes vedtak om bruk av tvang» har ingen agent, «tvang» er ikke en aktør.
            @"\b(?:avgjøres|treffes|fattes|besluttes|vedtas)\s+(?:(?!(?:om|vedtak|avgjørelse|beslutning)\b)[^\s.;,]+\s+){0,4}?av\s+" + Etter("fra")),

        Regex("vedtak-godkjennes-av",
            "«… skal/må godkjennes av X», «… må være godkjent av X», «Godkjenning … gis av X». IKKE «er godkjent av X» (tilstand/vilkår, ikke kompetanse).",
            "Ikke målt i docs/33 §1. [ENDRET, #352] Gir godkjenningskompetanse (familien styring), ikke vedtakskompetanse (Johanns beslutning 3); mønsteret krever at godkjenneren står i setningen.",
            new RegexMonsteroppsett(KreverFra: true, ObjektForan: true),
            @"\b(?:skal|må|kan)\s+(?:være\s+)?(?:godkjennes|godkjent)\s+av\s+" + Etter("fra"),
            @"\bGodkjenning\b" + Fritt + @"{0,80}?\bgis\s+av\s+" + Etter("fra")),

        Regex("vedtak-forvaltningsverb",
            "«X kan gi pålegg/dispensasjon om …», «X kan dispensere fra …», «X kan ilegge (overtredelsesgebyr) …», «X kan trekke tilbake/tilbakekalle …», «X kan fastsette (ytterligere) vilkår …» — verb som i forvaltningsretten er enkeltvedtak. Aldri etter «ikke».",
            "Ikke målt i docs/33 §1. Tatt med etter fasitens falske negative: energiloven uttrykker vedtakskompetanse nesten bare slik, ikke som «treffe vedtak». Verbet «pålegge» er tatt UT (se forkastede mønstre i målerapporten).",
            new RegexMonsteroppsett(KreverFra: true, AlleUttrykk: true),
            Start + Subjekt + Modal + @"(?!ikke\b)" + Fritt + @"{0,40}?\b(?<obj>(?:gi\s+(?:de\s+)?(?:pålegg|dispensasjon)|dispensere|ilegge|tilbakekalle|trekke\s+tilbake|fastsette\s+(?:ytterligere\s+)?vilkår)\b)",
            @"\b(?:kan|skal)\s+" + SubjektOmvendt + @"\s+(?<obj>(?:gi\s+(?:de\s+)?(?:pålegg|dispensasjon)|dispensere|ilegge|tilbakekalle|trekke\s+tilbake|fastsette\s+(?:ytterligere\s+)?vilkår)\b)"),

        Regex("vedtak-avgjor",
            "«X avgjør (i tvilstilfelle) …».",
            "Ikke målt separat i docs/33 §1 (del av «avgjøres av»-familien).",
            new RegexMonsteroppsett(KreverFra: true),
            Start + Subjekt + @"\s+avgjør\s+(?<obj>\S.*)"),

        // ---- K klagekompetanse med motpart ([ENDRET, #341] var R klageinstans_for — samme retning) -------------------------------------------------------------------
        Monster("klage-paklages-til",
            "«(Enkeltvedtak fattet av Y) … kan påklages (…) til X» → X klageinstans for Y. Y er null når setningen ikke sier hvem førsteinstansen er.",
            "docs/33 §1: «klageinstans for / påklages til» 1718 treff, 67 % presisjon. Førsteinstansen er ofte implisitt.",
            KlagePaklagesTil),

        Regex("klage-er-klageinstans",
            "«X er klageinstans (for enkeltvedtak truffet av Y)», «Klageinstans for Ys vedtak er X».",
            "docs/33 §1: «klageinstans for / påklages til» 1718 treff, 67 %.",
            new RegexMonsteroppsett(KreverFra: true),
            Start + Subjekt + @"\s+er\s+(?:også\s+)?klageinstans\b(?:\s+for\s+(?:enkelt)?vedtak(?:\s+(?:truffet|fattet))?\s+av\s+" + Etter("til") + ")?",
            @"\bKlageinstans\s+for\s+(?<tilgen>\p{L}+)\s+vedtak\s+er\s+" + Etter("fra")),

        Regex("klage-ikke-paklages",
            "«vedtak av Y … kan ikke påklages», «Ys vedtak kan ikke påklages» → negativ, uten klageinstans. Krever Y — «Vedtak om registrering kan ikke påklages» sier ingenting om en aktør.",
            "docs/33 §1: del av «klageinstans for / påklages til» (1718 treff, 67 %); negativ form ikke målt separat.",
            new RegexMonsteroppsett(KreverTil: true, Polaritet: "negativ"),
            @"\bvedtak\s+(?:fattet\s+av|truffet\s+av|av)\s+" + Etter("til") + @"[^.;]{0,80}?\b(?:ikke\s+kan|kan\s+ikke)\s+påklages",
            Start + @"(?<tilgen>\p{Lu}\p{L}+)\s+vedtak\s+kan\s+ikke\s+påklages"),

        // ---- R administrativt_underordnet ---------------------------------------------------------
        Regex("administrativt-underordnet",
            "«X er administrativt underordnet/underlagt Y».",
            "docs/33 §1: 775 treff på «underordnet», 13 % — signalet er KUN i frasen «administrativt underordnet», som er det eneste mønsteret tar.",
            new RegexMonsteroppsett(KreverFra: true),
            Start + Subjekt + @"\s+er\s+administrativt\s+(?:underordnet|underlagt)\s+" + Etter("til")),

        // ---- G har_medlemmer ----------------------------------------------------------------------
        Regex("har-medlemmer",
            "«X skal ha (minst) N medlemmer/dommere/representanter», «X består av N medlemmer». Til = substantivet etter tallet, slik det står.",
            "docs/33 §1: «består av N medlemmer» 147 treff, 100 % presisjon.",
            new RegexMonsteroppsett(KreverFra: true),
            Start + Subjekt + @"(?:\s+skal)?\s+(?:ha|har|bestå\s+av|består\s+av)\s+(?:minst\s+|inntil\s+|høyst\s+|i\s+alt\s+)?" + Tall
                + @"\s+(?:\p{L}+\s+)?(?<til>\p{L}*(?:medlemmer|dommere|representanter|personer))\b"),

        // ---- K oppnevningskompetanse med motpart ([ENDRET, #341] var R oppnevner) --------------------------------------------------------------------------
        Monster("oppnevnt-av",
            "«Y oppnevnt/utnevnt av X», «Y oppnevnes/utnevnes (som …) av X» → X oppnevner Y. Y = de ett–to ordene rett foran verbet, ellers null.",
            "docs/33 §1: «oppnevner / utnevner» 1422 treff, 33 % presisjon.",
            OppnevntAv),

        Regex("oppnevner-aktivt",
            "«X oppnevner/utnevner … til/av Y» («Kongen oppnevner medlemmene av Innstillingsrådet»). Y null hvis ingen «til/av» følger.",
            "docs/33 §1: «oppnevner / utnevner» 1422 treff, 33 %.",
            new RegexMonsteroppsett(KreverFra: true),
            Start + Subjekt + @"\s+(?:oppnevner|utnevner)\b(?:[^.;]{0,160}?\b(?:til|av)\s+(?!å\b)" + Etter("til") + ")?"),

        // ---- K instruksjonskompetanse, negativ ([ENDRET, #341] var R instruksjon) --------------------------------------------------------------
        Regex("instruksjon-kan-ikke-instrueres",
            "«X (er uavhengig og) kan ikke instrueres (av Y)» → negativ instruksjon, Y = null når agenten ikke står i setningen.",
            "docs/33 §1: «instruere» 908 treff, 27 % — og nesten bare NEGATIV («kan ikke instruere») = uavhengighet. Mønsteret tar bare den negative formen.",
            new RegexMonsteroppsett(KreverTil: true, Polaritet: "negativ"),
            Start + SubjektTil + @"(?:\s+er\s+[^.;]{0,80}?\s+og)?\s+(?:kan|skal)\s+ikke\s+instrueres\b(?:\s+av\s+" + Etter("fra") + ")?"),

        Regex("instruksjon-kan-ikke-instruere",
            "«X kan/skal ikke instruere Y», «X skal ikke gi instruks(er) til Y» → negativ instruksjon.",
            "docs/33 §1: «instruere» 908 treff, 27 %, nesten bare negativ.",
            new RegexMonsteroppsett(KreverFra: true, Polaritet: "negativ"),
            Start + Subjekt + @"\s+(?:kan|skal)\s+ikke\s+(?:instruere\s+" + Etter("til") + @"|gi\s+instrukse?r?\s+til\s+" + Etter("til") + ")"),

        // ---- Delegering ([ENDRET, #341] var R delegerer_til): «kan delegere» = K delegeringskompetanse, «delegeres til» = R har_delegert_til ----------------------------------------------------------------------
        Regex("delegerer-kan-delegere",
            "«X kan delegere (myndighet …) til Y», «X delegerer … til Y», «X kan bemyndige Y». Y null når den ikke kan bestemmes («til disse»).",
            "docs/33 §1: «delegerer til» 2875 treff, 47 % presisjon — nesten alltid avgrenset til paragraf (avgrensningen tolkes ikke her).",
            new RegexMonsteroppsett(KreverFra: true),
            Start + Subjekt + "(?:" + Modal + @"delegere|\s+delegerer)\b" + Fritt + @"{0,200}?\btil\s+(?!å\b)" + Etter("til"),
            Start + Subjekt + Modal + @"bemyndige\s+" + Etter("til"),
            Start + Subjekt + "(?:" + Modal + @"delegere|\s+delegerer)\b"),

        Regex("delegerer-delegeres-til",
            "«Xs myndighet (etter …) delegeres til Y» → X delegerer til Y (genitiv-s fjernet: «Kongens» → «Kongen»); «… delegeres til Y» uten X → fra null.",
            "docs/33 §1: «delegerer til» 2875 treff, 47 %.",
            new RegexMonsteroppsett(KreverTil: true),
            @"(?<fragen>\p{Lu}\p{L}+)\s+myndighet\b" + Fritt + @"{0,200}?\bdelegeres\s+(?:delvis\s+|også\s+)?til\s+" + Etter("til"),
            @"\bdelegeres\s+(?:delvis\s+|også\s+)?til\s+" + Etter("til")),

        // ---- K tilsynskompetanse ------------------------------------------------------------------
        Regex("tilsyn-forer-tilsyn",
            "«X (skal) føre(r) tilsyn/kontroll med at …» og «… med lovligheten/etterlevelsen/gjennomføringen/overholdelsen av …» — tilsyn med at REGELVERK følges. «Tilsyn med daglig leder/forliksrådets virksomhet» (tilsyn med en aktør) tas ikke.",
            "docs/33 §1: «fører tilsyn med at …» 2246 treff, ~33 % presisjon, og «tilsyn med aktør» ≈ 0 % som kompetanse. Første versjon tok alle objekter og fikk 5 av 9 mot fasiten; feilene var nettopp tilsyn med en aktør.",
            new RegexMonsteroppsett(KreverFra: true, AlleUttrykk: true),
            Start + Subjekt + @"(?:" + Modal + @"føre|\s+fører)\s+(?<obj>(?:tilsyn|kontroll)\s+med\s+(?:at|lovligheten|etterlevelsen|gjennomføringen|overholdelsen)\b)",
            @"\b(?:kan|skal)\s+" + SubjektOmvendt + @"\s+føre\s+(?<obj>(?:tilsyn|kontroll)\s+med\s+(?:at|lovligheten|etterlevelsen|gjennomføringen|overholdelsen)\b)"),

        // ---- [Ny, issue #341] K beslutningskompetanse og samordningskompetanse (Johanns leksikon) --------------------
        Regex("beslutning-beslutningsmyndighet",
            "«X har beslutningsmyndighet …» — øverst i kompetansehierarkiet, brukt når teksten ikke sier mer (sameloven § 2-1 fjerde ledd).",
            "Ikke målt i docs/33 §1. Tatt med etter Johanns beslutning 3 på #341 («beslutningsmyndighet» → beslutning).",
            new RegexMonsteroppsett(KreverFra: true),
            Start + Subjekt + @"\s+har\s+(?<obj>beslutningsmyndighet\b)"),

        Regex("samordning-samordne",
            "«X skal/kan samordne …», også sist i en oppramsing («skal planlegge, organisere, styre og samordne»). Passiv («skal samordnes med») tas ikke — den sier ikke hvem som har kompetansen.",
            "Ikke målt i docs/33 §1. Tatt med etter Johanns beslutning 3 på #341 («samordne» → samordning). [ENDRET, #368] Gir samordningsOPPGAVE (F), ikke kompetanse — Johanns beslutning om F og juristrunden (energiloven u160); modaliteten fra modalverbet.",
            new RegexMonsteroppsett(KreverFra: true),
            Start + Subjekt + PliktModal + @"(?:[^.;:]{0,60}?\s+og\s+)?(?<obj>samordne\b)"),

        // ---- [Ny, issue #353] P plikt overfor motpart (Johanns godkjenning 2026-10-08) -------------------------------
        // Modaliteten tas fra modalverbet (gruppen «modal», L14). Motparten er frasen etter «med/til/fra» fram til første
        // grense; Aktorfrase.Tolk avviser det som ikke kan være en aktør. Gjensidighet sluttes aldri: ett utsagn per subjekt.
        Regex("plikt-samarbeide",
            "«X skal/kan/bør samarbeide med Y», «X plikter å samarbeide med Y», og omvendt ordstilling («skal kommunen samarbeide med …»). Y = null når frasen ikke kan være en aktør («med andre»).",
            "docs/33 §1: «samarbeider med» 966 treff, 40 % presisjon (oppgavebundet, generisk motpart). Tatt inn etter Johanns godkjenning av #353 (energiloven:u27).",
            new RegexMonsteroppsett(KreverFra: true),
            Start + Subjekt + PliktModal + @"samarbeide\s+med\s+" + Frase("til"),
            @"\b(?<modal>skal|kan|bør)\s+" + SubjektOmvendt + @"\s+(?:også\s+)?samarbeide\s+med\s+" + Frase("til")),

        // [ENDRET, prosjekteierens avgjørelse 2026-12-17, docs/37 §12.5] Bare plikt («skal/bør/plikter å»). «kan inngå avtale» er
        // en adgang, ikke en plikt, og går til beslutning-kan-inngaa-avtale (K beslutning, a13 i juristrunden for aktørsveipet).
        Regex("plikt-inngaa-avtale",
            "«X skal inngå (samarbeids)avtale med Y», og omvendt ordstilling. Ikke «kan» (se beslutning-kan-inngaa-avtale).",
            "Ikke målt i docs/33 §1. Tatt inn etter Johanns godkjenning av #353 (helse- og omsorgstjenesteloven § 6-1, a44): avtaleplikten er en P-kant; den inngåtte avtalen er en ekstern kilde (#340).",
            new RegexMonsteroppsett(KreverFra: true),
            Start + Subjekt + PliktUtenKan + @"inngå\s+(?:en\s+)?\p{L}*avtaler?\s+med\s+" + Frase("til"),
            @"\b(?<modal>skal|bør)\s+" + SubjektOmvendt + @"\s+inngå\s+(?:en\s+)?\p{L}*avtaler?\s+med\s+" + Frase("til")),

        // [Ny, prosjekteierens avgjørelse 2026-12-17, docs/37 §12.5] «X kan inngå avtale med Y» er kompetanse (K beslutning), ikke
        // avtaleplikt: K er «kan», P er «skal» (docs/33 §4.5), og #356 bruker beslutning for avtaleinngåelse. Juristrunden for
        // aktørsveipet, a13 (ph.d.-forskriften for NTNU: «NTNU kan inngå avtale med en eller flere … institusjoner»).
        Regex("beslutning-kan-inngaa-avtale",
            "«X kan inngå (samarbeids)avtale med Y», og omvendt ordstilling («kan departementet inngå avtale med …»).",
            "Ikke målt i docs/33 §1. Tatt inn etter prosjekteierens avgjørelse 2026-12-17 (docs/37 §12.5, a13).",
            new RegexMonsteroppsett(KreverFra: true),
            Start + Subjekt + @"\s+(?:selv\s+)?kan\s+(?:også\s+|dessuten\s+|likevel\s+)?inngå\s+(?:en\s+)?\p{L}*avtaler?\s+med\s+" + Frase("til"),
            @"\bkan\s+" + SubjektOmvendt + @"\s+inngå\s+(?:en\s+)?\p{L}*avtaler?\s+med\s+" + Frase("til")),

        Etterbehandlet("plikt-dekkes-av",
            "«(Utgiftene til …) skal dekkes av X», «… dekkes av X» (normativ presens = skal). [ENDRET, juristgjennomgangen 2026-10-09] Betalingsmottakeren settes når teksten sier HVEM utgiftene er sine: genitiv først i setningen («Det regionale helseforetakets … utgifter») eller «som påføres Y» — ellers (formål: «utgiftene til X») null.",
            "Ikke målt i docs/33 §1 (finansiering sto utenfor strukturlaget til #353). Tatt inn etter Johanns godkjenning av #353 (spesialisthelsetjenesteloven:u269, a39).",
            new RegexMonsteroppsett(KreverFra: true, ObjektForan: true, AlleUttrykk: true, PresensErSkal: true),
            Betalingsmottaker,
            // [ENDRET, piloten #375] Ikke i en relativsetning uten modalverb: «utgifter som dekkes av andre tilskudd enn
            // rammetilskuddet» (barnehageloven § 19 a første ledd) beskriver hvilke utgifter som trekkes fra, og ga
            // «andre tilskudd enn rammetilskuddet» som pliktsubjekt og navnekandidat.
            @"\b(?:(?<modal>skal|kan|bør)\s+(?:de\s+|disse\s+)?(?:også\s+)?)?(?<!\bsom\s+)dekkes\s+(?:også\s+|bare\s+)?av\s+" + Frase("fra")),

        Regex("plikt-dekke-utgifter",
            "«X skal dekke (behandlings- og forpleinings)utgift(er/ene) …», «X dekker utgiftene …» ([ENDRET, juristgjennomgangen] normativ presens = skal). Til = null: objektet står etter verbet og sier hva utgiftene går til.",
            "Ikke målt i docs/33 §1. Den aktive formen av plikt-dekkes-av, samme leksikonregel-familie (betalingsplikt).",
            new RegexMonsteroppsett(KreverFra: true, PresensErSkal: true),
            Start + Subjekt + "(?:" + PliktModal + @"dekke|\s+dekker)\s+(?<obj>(?:[\p{L}\-]+\s+){0,4}?[\p{L}\-]*utgift\p{L}*)"),

        Regex("plikt-gi-opplysninger",
            "«X skal/plikter å gi (nødvendige) opplysninger (om …) til Y», «… utlevere informasjon til Y». Y påkrevd.",
            "Ikke målt i docs/33 §1 (informasjonsdeling sto utenfor strukturlaget til #353). Tatt inn etter Johanns godkjenning av #353 (energiloven:u201).",
            new RegexMonsteroppsett(KreverFra: true, KreverTil: true),
            Start + Subjekt + PliktModal + @"(?:gi|utlevere)\s+(?:(?:nødvendige|de|alle|slike|relevante|disse)\s+){0,2}(?:opplysninger|informasjon)(?:\s+om\s+[^.;,]{1,80}?)?\s+til\s+" + Frase("til")),

        Regex("plikt-innhente-uttalelse",
            "«X skal innhente (rådgivende) uttalelse(r) fra Y», og omvendt ordstilling. Y påkrevd («innhente uttalelser» uten «fra» er saksforberedelse, som står utenfor, docs/33 §4.4).",
            "Ikke målt i docs/33 §1. Tatt inn etter Johanns godkjenning av #353 (konsultasjonsplikt).",
            new RegexMonsteroppsett(KreverFra: true, KreverTil: true),
            Start + Subjekt + PliktModal + @"innhente\s+(?:\p{L}+\s+){0,2}?uttalelser?n?\s+fra\s+" + Frase("til"),
            @"\b(?<modal>skal|kan|bør)\s+" + SubjektOmvendt + @"\s+innhente\s+(?:\p{L}+\s+){0,2}?uttalelser?n?\s+fra\s+" + Frase("til")),

        // ---- [Ny, issue #368] F oppgave/funksjon (Johanns beslutning 2026-10-15, begrepsmanualen docs/profil/02 §F) --------------
        // En oppgave gir aldri K eller P i seg selv. Modaliteten tas fra modalverbet (gruppen «modal»), objektet (oppgaven) er resten
        // av setningen fra oppgaveordet — påkrevd på F, så mønstrene krever et objekt. Det oppgaven gjelder (til) settes ikke: «for
        // personer som oppholder seg i kommunen» er en beskrivelse, ikke en node mønsterlaget kan slå opp.
        // [FJERNET, issue #368, Johanns beslutning på PR #381 2026-10-16] «oppgave-sorge-for» («X skal sørge for (at) …» →
        // sorge_for_ansvar). Målt mot fasiten: 36 treff, 5 riktige (13,9 % presisjon, 25 % gjenfinning) — 27 uten rad i fasiten,
        // blant dem saksbehandling («Retten skal sørge for at dom i straffesak blir forkynt»), og juristrunden viste at «sørge for at»
        // også kan være P konsultasjon eller P avtale. Typen sorge_for står; den settes av juristrunder og KI-laget, ikke av ordet alene.
        // Står i «Forkastede mønstre» i maling-monster.md.

        Regex("oppgave-fore-oversikt",
            "«X skal føre (en) oversikt/register/fortegnelse over …», «X fører register over …», og passiv «Registeret/Fortegnelse(n) over … føres av X» (normativ presens = skal).",
            "Ikke målt i docs/33 §1. Tatt inn etter #368 (domstolloven u171/u198: «Fortegnelse over de valgte meddommere føres av kommunen», «Registeret over sidegjøremål føres av domstoladministrasjonen»).",
            new RegexMonsteroppsett(KreverFra: true, PresensErSkal: true),
            Start + Subjekt + "(?:" + PliktModal + @"føre|\s+fører)\s+(?<obj>(?:en\s+|et\s+)?(?:oversikt|register|fortegnelse)\b)",
            @"(?<obj>(?:Registeret|Registret|Fortegnelsen|Fortegnelse|Oversikten|Oversikt)\b[^.;]{0,150}?)\s+(?:(?<modal>skal)\s+)?føres\s+av\s+" + Etter("fra")),

        Regex("oppgave-veilede",
            "«X skal veilede (om) …», «X skal gi veiledning (om) …», og omvendt ordstilling. Veiledning går til den som skal etterleve eller bruke regelverket; råd til den som skal avgjøre noe er rådgivning (begrepsmanualen §F).",
            "Ikke målt i docs/33 §1. Tatt inn etter #368 (barnehageloven-piloten #375: «veilede og påse»).",
            new RegexMonsteroppsett(KreverFra: true),
            Start + Subjekt + PliktModal + @"(?:\p{L}+\s+og\s+)?(?<obj>(?:veilede|gi\s+(?:\p{L}+\s+)?veiledning)\b)",
            @"\b(?<modal>skal|kan|bør)\s+" + SubjektOmvendt + @"\s+(?:også\s+)?(?<obj>(?:veilede|gi\s+(?:\p{L}+\s+)?veiledning)\b)"),

        Regex("oppgave-pase",
            "«X skal påse at …», og omvendt ordstilling. En kontrolloppgave: aktøren skal følge med på at andre etterlever regelverket, uten at uttrykket selv gir hjemmel til å undersøke eller reagere (det er K tilsyn/pålegg med egen hjemmel).",
            "Ikke målt i docs/33 §1. Tatt inn etter juristrunden i #368 (barnehageloven § 10 «påse at» mot § 53 «fører tilsyn med»).",
            new RegexMonsteroppsett(KreverFra: true),
            Start + Subjekt + PliktModal + @"(?:[\p{L}\s,]{0,60}?\s+og\s+)?påse\s+at\s+(?<obj>\S)",
            @"\b(?<modal>skal|kan|bør)\s+" + SubjektOmvendt + @"\s+(?:også\s+)?påse\s+at\s+(?<obj>\S)"),

        Regex("oppgave-forvalte",
            "«X skal forvalte …» — ansvaret for å forvalte et regelverk, en ordning, et register eller et fond. Objektet er det som forvaltes. (En ORDNING som forvaltes, er i tillegg R forvaltes_av, #353 — det avgjøres ikke av ordlyden alene.)",
            "Ikke målt i docs/33 §1. Tatt inn etter #368 (folketrygdloven § 21-11 a: «Helsedirektoratet skal forvalte kapittel 5»).",
            new RegexMonsteroppsett(KreverFra: true),
            Start + Subjekt + PliktModal + @"(?<obj>forvalte\b)"),

        // ---- A har_sete_i -------------------------------------------------------------------------
        Regex("har-sete-i",
            "«X har (sitt) sete i Y», «X skal ha sitt sete i Y».",
            "Ikke målt i docs/33 §1. Fast lovformulering for sete; Y tas slik den står («rikets hovedstad»), uten oppslag.",
            new RegexMonsteroppsett(KreverFra: true, KreverTil: true),
            Start + Subjekt + @"(?:\s+skal)?\s+(?:ha|har)\s+(?:sitt\s+)?sete\s+i\s+" + Etter("til")),

        // ---- O bestar_av / del_av, A har_sete_i: strukturerte lister i inndelingsforskrifter -------
        Monster("inndeling-kommune-i-fylke",
            "«kommunene A, B og C i X fylke» → X fylke består av hver kommune ([ENDRET, #378 C9] var «hver kommune er del av X fylke»). Samme listeregel som de andre inndelingsmønstrene; «fra og med …»-lister tas ikke.",
            "Ikke målt i docs/33 §1. Fylkestilhørigheten står eksplisitt i setningen.",
            Inndeling.KommuneIFylke),

        // [FJERNET, issue #312, 2026-10-08] «inndeling-har-rettskretsen» («X fylke har rettskretsen N tingrett» → N del_av
        // X fylke). Mønsteret uttrykte rettskretsen som et område med tingrettens navn — modellen Johann forkastet i
        // fasitkontrollen (#312): rettskretsen har ikke eget navn, og tingretten er et organ, ikke et område. Fasiten for
        // domstolloven er rettet tilsvarende (data/fasit/strukturmodell/rettelse-312-domstolinndeling.py), og de fire
        // radene mønsteret traff, er fjernet der. Inndeling.HarRettskretsen står igjen ubrukt som spor.

        // [ENDRET, issue #312] Var O «sammensetning_omrade/bestar_av» (rettskretsen N består av kommunene). Nå A
        // «ansvarsomrade/har_ansvarsomrade»: tingretten har ansvarsområde direkte til kommunene teksten nevner (Johanns
        // funn 2026-10-07 på #312). Samme regex, samme endepunkter — bare kanttypen.
        Monster("inndeling-rettskrets",
            "«(… har rettskretsen) N tingrett, med rettssted(er) i …, som dekker kommunene A, B og C» → N har ansvarsområde i hver kommune; «som dekker A kommune» → én.",
            "docs/33 §1 nevner strukturerte kommunelister i inndelingsforskrifter som høypresisjonskilde (ikke tallfestet).",
            s => Inndeling.Rettskrets(s, kommuner: true)),

        Monster("inndeling-rettssted",
            "Samme struktur som inndeling-rettskrets: «N tingrett, med rettssteder i A og B, …» → N har sete i A og i B.",
            "Samme kilde som inndeling-rettskrets.",
            s => Inndeling.Rettskrets(s, kommuner: false)),

        Monster("inndeling-kommuneliste",
            "«Navn (/samisk navn): kommunene A, B og C i X fylke (og kommunene …)» og «… samt fylkene A, B og C» → Navn består av hvert listeelement. Lister som er definert ved retning («fra og med … og nordover») tas IKKE.",
            "Strukturerte kommunelister (docs/33 §1, ikke tallfestet). Retnings- og komplementdefinisjoner kan ikke avgjøres uten et områderegister (#312).",
            Inndeling.Kommuneliste),

        Monster("inndeling-utgjor",
            "«Lagsognene/Kommunene/Fylkene A, B og C utgjør N» → N består av hvert element.",
            "Strukturerte lister i inndelingsforskrifter (docs/33 §1, ikke tallfestet).",
            Inndeling.Utgjor),

        // [ENDRET, issue #312, 2026-10-08] Var O «N bestar_av A tingrett» — et område som består av et organ, som bare
        // ga mening med den forkastede rettskrets-aktøren (rk_*, samme navn som tingretten). Nå det teksten sier:
        // tingretten SOGNER TIL lagsognet, som «annet:sogner_til» (aktør → område; ingen typekode i FORMAT.md passer).
        // Strukturen bak — kommunene inngår i lagsognet via tingrettens kommuner — avledes av DomstolinndelingTolker.
        Monster("inndeling-sogner",
            "«Til lagsognet/rettskretsen N sogner A tingrett og B tingrett» → A sogner til N, B sogner til N.",
            "Strukturerte lister i inndelingsforskrifter (docs/33 §1, ikke tallfestet).",
            s => Inndeling.Sogner(s).Select(f => f with { Fra = f.Til, Til = f.Fra }).ToList()),

        Monster("inndeling-bestar-av-liste",
            "«N består (i tillegg) av A, B og C», der ALLE elementene er egennavn (stor forbokstav). «Styret består av ni medlemmer» tas ikke (det er har-medlemmer).",
            "Ikke målt i docs/33 §1. Generell listeform; kravet om egennavn holder organsammensetning ute.",
            Inndeling.BestarAvListe),
    ];

    // [ENDRET, issue #341, Johanns beslutning 3] Kategori, type og normform kommer fra leksikonet (kompetanseleksikon.json),
    // slått opp på mønsterets id — regex-en står her, betydningen der. Før #341 sto kategori/type som literaler i hvert kall.
    private static Strukturmonster Regex(string id, string beskrivelse, string korpus,
        RegexMonsteroppsett oppsett, params string[] uttrykk)
    {
        var kompilert = uttrykk.Select(u => new Regex(u, Valg)).ToList();
        return Monster(id, beskrivelse, korpus, setning => RegexMonster.Finn(setning, oppsett, kompilert));
    }

    private static Strukturmonster Monster(string id, string beskrivelse, string korpus, Func<string, IReadOnlyList<Monsterfunn>> finn)
    {
        var regel = Kompetanseleksikon.For(id);
        return new Strukturmonster(id, regel.Kategori, regel.Type, beskrivelse, korpus, finn) { Normform = regel.Normform };
    }

    // [Ny, issue #353, juristgjennomgangen 2026-10-09] Et regex-mønster med etterbehandling av funnene (betalingsmottakeren).
    private static Strukturmonster Etterbehandlet(string id, string beskrivelse, string korpus, RegexMonsteroppsett oppsett,
        Func<string, IReadOnlyList<Monsterfunn>, IReadOnlyList<Monsterfunn>> etter, params string[] uttrykk)
    {
        var kompilert = uttrykk.Select(u => new Regex(u, Valg)).ToList();
        return Monster(id, beskrivelse, korpus, setning => etter(setning, RegexMonster.Finn(setning, oppsett, kompilert)));
    }

    // Hvem utgiftene er sine: «… som påføres fylkeskommuner og kommuner ved valg …» eller genitiv først i setningen foran «utgift»
    // («Det regionale helseforetakets behandlings- og forpleiningsutgifter …»). «Utgiftene til X» (formål) gir ingenting.
    private static readonly Regex SomPaafores = new(
        @"\bsom\s+påføres\s+(?<til>[^.;,]+?)(?=\s+(?:ved|i|for|til|under|etter|når|dekkes)\b|[.;,])", Valg);
    private static readonly Regex GenitivForanUtgift = new(
        @"^\[?(?<gen>\p{Lu}[\p{L}\-]*(?:\s+\p{L}[\p{L}\-]*){0,4}?s)\s+(?:[\p{L}\-]+\s+(?:og\s+)?){0,5}?[\p{L}\-]*utgift", Valg);

    private static IReadOnlyList<Monsterfunn> Betalingsmottaker(string setning, IReadOnlyList<Monsterfunn> funn)
    {
        if (funn.Count == 0) return funn;
        IReadOnlyList<string> til = [];
        var p = SomPaafores.Match(setning);
        if (p.Success) til = Aktorfrase.Tolk(p.Groups["til"].Value);
        if (til.Count == 0)
        {
            var g = GenitivForanUtgift.Match(setning);
            var ord = g.Success ? g.Groups["gen"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries) : [];
            if (ord.Length > 0 && Aktorfrase.UtenGenitiv(ord[^1]) is { } siste)
            {
                til = Aktorfrase.Tolk(string.Join(' ', ord[..^1].Append(siste)));
            }
        }
        return til.Count == 0 ? funn : funn.Select(f => f.Til.Count == 0 ? f with { Til = til } : f).ToList();
    }

    // ---- Spesialmønstre som trenger mer enn ett uttrykk per setning ---------------------------------

    private static readonly Regex PaklagesTil = new(
        @"\bpåklages\b[^.;]{0,100}?\btil\s+(?!å\b)" + Etter("fra"), Valg);

    private static readonly Regex IkkePaklages = new(@"\b(?:ikke\s+kan|kan\s+ikke|ikke)\s+påklages\b", Valg);

    private static readonly Regex Forsteinstans = new(
        @"\b(?:fattet|truffet)\s+av\s+" + Etter("til") + @"|^\[?(?<tilgen>\p{Lu}\p{L}+)\s+vedtak\b", Valg);

    private static IReadOnlyList<Monsterfunn> KlagePaklagesTil(string setning)
    {
        var m = PaklagesTil.Match(setning);
        if (!m.Success) return [];
        // «… ikke kan påklages til …» er ikke en klageinstans — den negative formen har eget mønster.
        if (IkkePaklages.IsMatch(setning[..(m.Index + "påklages".Length)])) return [];

        var fra = Aktorfrase.Tolk(m.Groups["fra"].Value);
        if (fra.Count == 0) return [];

        IReadOnlyList<string> til = [];
        var forste = Forsteinstans.Match(setning[..m.Index]);
        if (forste.Success)
        {
            til = forste.Groups["til"].Success
                ? Aktorfrase.Tolk(forste.Groups["til"].Value)
                : Aktorfrase.UtenGenitiv(forste.Groups["tilgen"].Value) is { } u ? Aktorfrase.Tolk(u) : [];
        }
        return [new Monsterfunn(RegexMonster.Sitat(setning), fra, til, null, "positiv")];
    }

    private static readonly Regex OppnevntAvUttrykk = new(
        @"\b(?<verb>oppnevnt|utnevnt|oppnevnes|utnevnes|oppnevnte|utnevnte)\s+(?:som\s+\p{L}+\s+)?av\s+" + Etter("fra"), Valg);

    private static readonly Regex HjelpeverbBakerst = new(@"(?:\s+(?:som|er|blir|ble|skal|kan|bli|være|eller|og))+$", Valg);

    // Setningsinitialt subjekt for finitt passiv: ordene fra starten fram til første komma/preposisjon
    // («Dommere til Høyesterett, lagmannsrettene … utnevnes … av Kongen» → «Dommere»).
    private static readonly Regex SubjektForstISetningen = new(@"^\[?(?<np>\p{Lu}[\p{L}\-]*(?:\s+\p{Ll}[\p{L}\-]*){0,2}?)(?=\s+(?:til|for|i|av|på|som|skal|kan|oppnevnes|utnevnes)\b|,)", Valg);

    private static IReadOnlyList<Monsterfunn> OppnevntAv(string setning)
    {
        var funn = new List<Monsterfunn>();
        foreach (Match m in OppnevntAvUttrykk.Matches(setning))
        {
            var fra = Aktorfrase.Tolk(m.Groups["fra"].Value);
            if (fra.Count == 0) continue;

            IReadOnlyList<string> til = [];
            var verb = m.Groups["verb"].Value;
            if (verb is "oppnevnes" or "utnevnes")
            {
                // [ENDRET, #307, 2026-10-07] Finitt passiv i hovedsetning: den som oppnevnes er SUBJEKTET,
                // ikke ordet rett foran verbet. Målt: første versjon ga «Kongen → jordskifterettene» for
                // «Dommere til Høyesterett, …, tingrettene og jordskifterettene utnevnes … av Kongen».
                var subjekt = SubjektForstISetningen.Match(setning);
                if (subjekt.Success) til = Aktorfrase.Tolk(subjekt.Groups["np"].Value);
            }
            else
            {
                // Partisipp som etterstilt attributt: den som oppnevnes står rett foran
                // («særskilt klagenemnd oppnevnt av Sametinget»). Prøv de to siste ordene, så det siste;
                // hjelpeverb og «som» skrelles av først. Ellers null.
                var foran = HjelpeverbBakerst.Replace(setning[..m.Index].TrimEnd(' ', ','), "");
                var ord = foran.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (ord.Length >= 2 && !ord[^2].EndsWith(',')) til = Aktorfrase.Tolk(ord[^2] + " " + ord[^1]);
                if (til.Count == 0 && ord.Length >= 1) til = Aktorfrase.Tolk(ord[^1]);
            }

            funn.Add(new Monsterfunn(RegexMonster.Sitat(setning), fra, til, null, "positiv"));
        }
        return funn;
    }
}
