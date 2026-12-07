using System.Xml;
using System.Xml.Schema;

namespace RegelIde.Kildekonvertering.Tests;

/// <summary>
/// Faktisk skjemavalidering av <see cref="AknXmlSkriver"/>s output mot den offisielle AKN 3.0-skjemaen
/// (akomantoso30.xsd, OASIS LegalDocML v1.0, godkjent 2018-08-29 — vendoret i Testdata/Xsd/, se
/// RegelIde.Kildekonvertering.Tests.csproj). IKKE en håndkontrollert "ser riktig ut"-sjekk, og IKKE en
/// hjemmesnekret delmengde av skjemaet — <see cref="System.Xml.Schema.XmlSchemaSet"/> +
/// <see cref="XmlReaderSettings.ValidationType"/>=Schema kjører hele XSD-en, inkludert
/// innholdsmodeller (elementrekkefølge/-kardinalitet), attributt-krav og nøkkelbegrensninger
/// (f.eks. unik eId).
///
/// Bakgrunn: docs/13-backlog.md pkt. 9 og docs/15-handbok-dokumentgraf-notat.md §9.5/§14 dokumenterte
/// to konkrete brudd funnet ved manuell skjemavalidering (bar <c>kildeId</c>-attributt, manglende
/// <c>FRBRdate</c>). En fullstendig kjøring av EKTE skjemaet mot ekte Lovdata-fixtures under selve
/// rettingen av disse to bruddene avdekket ytterligere fire (duplikat/manglende-href
/// TLCOrganization, ugyldig "end"-attributt, feilplassert authorialNote, manglende "name" på
/// hcontainer) — alle rettet i samme omgang, se AknXmlSkriver.cs sine doc-kommentarer for hver.
///
/// Denne testen er derfor den egentlige regresjonsvakten for HELE settet, ikke bare de to opprinnelig
/// navngitte bruddene — en fremtidig endring som (re)introduserer NOEN av de seks skal feile her.
/// </summary>
public class AknXmlSkjemaValideringTests
{
    private static readonly XmlSchemaSet Skjema = LastAknSkjema();

    private static XmlSchemaSet LastAknSkjema()
    {
        var xsdMappe = Path.Combine(AppContext.BaseDirectory, "Testdata", "Xsd");
        var settings = new XmlReaderSettings();
        var skjemasett = new XmlSchemaSet();

        using (var xmlXsdReader = XmlReader.Create(Path.Combine(xsdMappe, "xml.xsd"), settings))
        {
            skjemasett.Add("http://www.w3.org/XML/1998/namespace", xmlXsdReader);
        }
        using (var aknXsdReader = XmlReader.Create(Path.Combine(xsdMappe, "akomantoso30.xsd"), settings))
        {
            skjemasett.Add(null, aknXsdReader);
        }

        skjemasett.Compile();
        return skjemasett;
    }

    /// <summary>
    /// Kjører <paramref name="aknXml"/> gjennom en ekte validerende <see cref="XmlReader"/> og returnerer
    /// alle skjemafeil/-advarsler (linje:posisjon + melding), i motsetning til å kaste på første feil —
    /// slik at et testfeilende assert viser HELE listen, ikke bare den første feilen.
    /// </summary>
    internal static List<string> Valider(string aknXml)
    {
        var feil = new List<string>();
        IXmlLineInfo? posisjon = null;

        var settings = new XmlReaderSettings
        {
            ValidationType = ValidationType.Schema,
            Schemas = Skjema,
        };
        settings.ValidationEventHandler += (_, e) =>
        {
            var p = posisjon is null ? "?:?" : $"{posisjon.LineNumber}:{posisjon.LinePosition}";
            feil.Add($"L{p} [{e.Severity}] {e.Message}");
        };

        using var reader = XmlReader.Create(new StringReader(aknXml), settings);
        posisjon = (IXmlLineInfo)reader;
        while (reader.Read())
        {
        }

        return feil;
    }

    [Fact]
    public void AknXml_for_alkoholloven_validerer_mot_offisiell_akn30_skjema()
    {
        var resultat = LovdataKonverterer.Konverter(Testdata.LesAlkoholloven(), new DateOnly(2026, 8, 12));
        var feil = Valider(resultat.AknXml);
        Assert.True(feil.Count == 0, $"{feil.Count} skjemafeil i AKN-XML for alkoholloven:\n{string.Join("\n", feil)}");
    }

    [Fact]
    public void AknXml_for_alkoholforskriften_validerer_mot_offisiell_akn30_skjema()
    {
        var resultat = LovdataKonverterer.Konverter(Testdata.LesAlkoholforskriften(), new DateOnly(2026, 8, 12));
        var feil = Valider(resultat.AknXml);
        Assert.True(feil.Count == 0, $"{feil.Count} skjemafeil i AKN-XML for alkoholforskriften:\n{string.Join("\n", feil)}");
    }

    [Fact]
    public void AknXml_for_forvaltningsloven_validerer_mot_offisiell_akn30_skjema()
    {
        var resultat = LovdataKonverterer.Konverter(Testdata.LesForvaltningsloven(), new DateOnly(2026, 8, 12));
        var feil = Valider(resultat.AknXml);
        Assert.True(feil.Count == 0, $"{feil.Count} skjemafeil i AKN-XML for forvaltningsloven:\n{string.Join("\n", feil)}");
    }

    [Fact]
    public void Opphevet_paragraf_validerer_ogsa_mot_skjemaet()
    {
        // Alkoholloven §1-12/§1-13 er opphevet med dato (se AlkohollovenKonverteringTests) — dette er
        // spesifikt banen som tidligere skrev det ugyldige "end"-attributtet og <proprietary>-barnet.
        // Egen test (i tillegg til den generelle over) for å gjøre regresjonsformålet eksplisitt.
        var resultat = LovdataKonverterer.Konverter(Testdata.LesAlkoholloven(), new DateOnly(2026, 8, 12));
        var opphevetParagraf = resultat.Noder.First(n => n.NodeType == NodeType.Paragraf && n.Opphevet && n.OpphevetDato is not null);
        Assert.Contains($"eId=\"{opphevetParagraf.Eid}\"", resultat.AknXml);

        var feil = Valider(resultat.AknXml);
        Assert.True(feil.Count == 0, $"{feil.Count} skjemafeil:\n{string.Join("\n", feil)}");
    }

    /// <summary>
    /// [Ny, fler-verdi-departement, 2026-09-04] AknXmlSkriver skriver nå ETT <c>&lt;regelIde:ansvarligDepartement&gt;</c>-
    /// element PER departement (se klassens kommentar i AknXmlSkriver.cs) — verifiserer her, mot den
    /// EKTE offisielle skjemaen (ikke bare en antagelse), at flere gjentatte elementer av samme navn
    /// inni &lt;proprietary&gt; faktisk er skjemalovlig («ingen gjettet fallback» — samme prinsipp som
    /// resten av denne testklassen).
    /// </summary>
    [Fact]
    public void AknXml_med_flere_ansvarligDepartement_elementer_validerer_mot_skjemaet()
    {
        var html = Testdata.LesAlkoholloven().Replace(
            "<dd class=\"ministry\"><ul><li>Helse- og omsorgsdepartementet</li></ul></dd>",
            "<dd class=\"ministry\"><ul><li>Helse- og omsorgsdepartementet</li><li>Nærings- og fiskeridepartementet</li></ul></dd>");
        var resultat = LovdataKonverterer.Konverter(html, new DateOnly(2026, 9, 4));

        Assert.Equal(2, resultat.AknXml.Split("<regelIde:ansvarligDepartement>").Length - 1);

        var feil = Valider(resultat.AknXml);
        Assert.True(feil.Count == 0, $"{feil.Count} skjemafeil:\n{string.Join("\n", feil)}");
    }

    /// <summary>
    /// [Ny, avslutningsnode-runden, 2026-10-09, issue #361] De nye formene AknXmlSkriver bruker for
    /// avslutningsnoder (&lt;list&gt; med &lt;wrapUp&gt; etter et ledd, etter et punkt og direkte under
    /// en paragraf, og flere lister i samme ledd) valideres mot det ekte skjemaet. Alkoholforskriften
    /// (§ 7-2, § 14-3 punkt 14) og forvaltningsloven (§ 18 d, § 28) over dekker ledd og punkt med én liste.
    /// </summary>
    [Theory]
    [InlineData("energiloven § 10-2 (ekte)", "")]
    [InlineData("liste direkte under paragrafen + leddfortsettelse", "paragraf")]
    [InlineData("to lister med tekst etter hver", "to-lister")]
    [InlineData("liste direkte under paragrafen, ledd etter, fotnote", "paragraf-fotnote")]
    public void AknXml_med_avslutningsnoder_validerer_mot_skjemaet(string beskrivelse, string variant)
    {
        var ol = AvslutningsnodeKonverteringTests.Liste;
        var html = variant switch
        {
            "" => Testdata.LesEnergilovenUtdrag10_2(),
            "paragraf" => Avslutningsutdrag.MedParagrafinnhold(
                ol("kapittel-11-paragraf-3", "a", "b") + "<p class=\"leddfortsettelse\">Avslutning.</p>"),
            "to-lister" => Avslutningsutdrag.MedParagrafinnhold(
                "<article class=\"legalP\" id=\"kapittel-11-paragraf-3-ledd-1\">Innledning:" + ol("l1", "a") + "Mellom:" +
                ol("l2", "b") + "Slutt.</article>"),
            "paragraf-fotnote" => Avslutningsutdrag.MedParagrafinnhold(
                ol("kapittel-11-paragraf-3", "a") + "<p class=\"leddfortsettelse\">Avslutning.</p>" +
                "<article class=\"legalP\" id=\"kapittel-11-paragraf-3-ledd-1\">Ledd.</article>" +
                "<footer class=\"footnotes\"><article class=\"footnote\" data-name=\"1\"><span class=\"footnoteLabel\">1</span> Note.</article></footer>"),
            _ => throw new ArgumentException(variant),
        };
        var resultat = LovdataKonverterer.Konverter(html, new DateOnly(2026, 10, 9));
        Assert.Contains("<wrapUp ", resultat.AknXml);

        var feil = Valider(resultat.AknXml);
        Assert.True(feil.Count == 0, $"{feil.Count} skjemafeil ({beskrivelse}):\n{string.Join("\n", feil)}");
    }

    /// <summary>
    /// [Ny, issue #508] Underledd (&lt;subparagraph&gt; uten &lt;num&gt;, etter leddets punkter og avslutning) og overskrift på et nummerert ledd
    /// (&lt;heading&gt;) valideres mot det ekte skjemaet, i de ekte utdragene fixture-testene bruker.
    /// </summary>
    [Theory]
    [InlineData("ferieloven-LOV-1988-04-29-21-utdrag-5-9.html")]
    [InlineData("permitteringslonnsloven-LOV-1988-05-06-22-utdrag-1-6.html")]
    [InlineData("sjotransport-LOV-1992-12-04-121-utdrag-sttl3-a3-a5.html")]
    [InlineData("skatteloven-LOV-1999-03-26-14-utdrag-10-5.html")]
    [InlineData("tollavgiftsforskriften-FOR-2022-10-27-1938-utdrag-4-1-1.html")]
    [InlineData("forskrift-FOR-2015-12-18-1824-utdrag-5-11.html")]
    [InlineData("lov-1999-06-18-40-utdrag-7.html")]
    public void AknXml_med_underledd_og_overskrift_validerer_mot_skjemaet(string fil)
    {
        var resultat = LovdataKonverterer.Konverter(Testdata.LesUtdrag(fil), new DateOnly(2026, 11, 27));
        var feil = Valider(resultat.AknXml);
        Assert.True(feil.Count == 0, $"{feil.Count} skjemafeil ({fil}):\n{string.Join("\n", feil)}");
    }
}
