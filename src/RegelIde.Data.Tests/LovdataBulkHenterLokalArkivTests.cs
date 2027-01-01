using System.Text;
using SharpCompress.Common;
using SharpCompress.Writers;
using SharpCompress.Writers.Tar;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, 2027-01-01] <c>RegelIde:Lovdata:LokalArkivmappe</c>: arkivet leses fra en mappe, og nettet brukes ikke. Handleren kaster
/// hvis HttpClient likevel blir brukt.
/// </summary>
public class LovdataBulkHenterLokalArkivTests
{
    private sealed class IngenNettHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException($"Nettet skal ikke brukes: {request.RequestUri}");
    }

    private static string LagMappeMedArkiv(string oppføring, string innhold)
    {
        var mappe = Directory.CreateTempSubdirectory("lovdata-lokalarkiv-").FullName;
        using var fil = File.Create(Path.Combine(mappe, "gjeldende-sentrale-forskrifter.tar.bz2"));
        using var skriver = new TarWriter(fil, new TarWriterOptions(CompressionType.BZip2, finalizeArchiveOnClose: true));
        using var data = new MemoryStream(Encoding.UTF8.GetBytes(innhold));
        skriver.Write(oppføring, data, DateTime.UnixEpoch);
        return mappe;
    }

    [Fact]
    public async Task Leser_forskriften_fra_arkivet_i_mappa_uten_nett()
    {
        var mappe = LagMappeMedArkiv("sf/sf-20170419-0674.xml", "<html>æøå</html>");
        try
        {
            using var http = new HttpClient(new IngenNettHandler());
            var henter = new LovdataBulkHenter(http, mappe);

            Assert.Equal("<html>æøå</html>", await henter.HentRaaHtmlAsync("FOR-2017-04-19-674"));
        }
        finally
        {
            Directory.Delete(mappe, recursive: true);
        }
    }

    [Fact]
    public async Task Mangler_arkivfila_kastes_det_uten_nedlasting()
    {
        var mappe = Directory.CreateTempSubdirectory("lovdata-lokalarkiv-").FullName;
        try
        {
            using var http = new HttpClient(new IngenNettHandler());
            var henter = new LovdataBulkHenter(http, mappe);

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => henter.HentRaaHtmlAsync("FOR-2017-04-19-674"));
            Assert.Contains("LokalArkivmappe", ex.Message);
        }
        finally
        {
            Directory.Delete(mappe, recursive: true);
        }
    }
}
