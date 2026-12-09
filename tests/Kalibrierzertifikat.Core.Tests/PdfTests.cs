using Kalibrierzertifikat.Pdf;
using Xunit.Abstractions;

namespace Kalibrierzertifikat.Core.Tests;

public sealed class PdfTests(ITestOutputHelper ausgabe) : IDisposable
{
    private readonly string _ordner = Directory.CreateTempSubdirectory("vqc_test_").FullName;

    public void Dispose()
    {
        try { Directory.Delete(_ordner, recursive: true); } catch (IOException) { }
    }

    private static readonly Kopfdaten Kopf = new()
    {
        Maschinentyp = "Amada VQC 12/20 (R3)",
        Artikelnummer = "41419870",
        Seriennummer = "195943",
        Kalibrierblechnummer = "108",
        Pruefer = "Test",
        Erstellungsdatum = new DateOnly(2026, 12, 9),
    };

    private static Auswertung KleineAuswertung()
    {
        var rnd = new Random(1);
        var werte = Enumerable.Range(0, 2000).Select(_ =>
        {
            double soll = Lochraster.Standard.Nennmasse[rnd.Next(Lochraster.Standard.Nennmasse.Count)] + rnd.NextDouble() * 0.02;
            double abw = (rnd.NextDouble() - 0.5) * 0.08;
            return new Messwert(soll, soll + abw, abw);
        }).ToArray();
        var datei = new Messdatei
        {
            Dateipfad = @"C:\Daten\Testmessung.txt",
            Zeichnung = "Kalibrierblech_Test",
            Pruefdatum = new DateOnly(2026, 11, 30),
            Uhrzeit = new TimeOnly(15, 31),
            Messwerte = werte,
            Fehler = [new Lesefehler(17, "Sollwert ist keine Zahl", "x")],
            Hinweise = [],
        };
        return Auswerter.Auswerten(datei, Toleranzparameter.Standard);
    }

    private static void IstPdf(string pfad)
    {
        Assert.True(File.Exists(pfad), pfad);
        var kopf = new byte[5];
        using (var f = File.OpenRead(pfad)) f.ReadExactly(kopf);
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(kopf));
    }

    [Fact]
    public void Erzeugt_beide_PDFs_mit_Seriennummer_im_Namen()
    {
        var d = PdfErzeuger.Erzeugen(KleineAuswertung(), Kopf, _ordner);

        Assert.Equal(Path.Combine(_ordner, "195943_Prüfzertifikat.pdf"), d.Zertifikat);
        Assert.Equal(Path.Combine(_ordner, "195943_Prüfzertifikat_Detail.pdf"), d.Detail);
        IstPdf(d.Zertifikat);
        IstPdf(d.Detail);
        Assert.Empty(Directory.GetFiles(_ordner, "*.tmp"));
    }

    [Fact]
    public void Zaehlt_bei_vorhandenen_Dateien_hoch()
    {
        var a = KleineAuswertung();
        var d1 = PdfErzeuger.Erzeugen(a, Kopf, _ordner);
        var d2 = PdfErzeuger.Erzeugen(a, Kopf, _ordner);
        var d3 = PdfErzeuger.Erzeugen(a, Kopf, _ordner);

        Assert.EndsWith("195943_Prüfzertifikat_2.pdf", d2.Zertifikat);
        Assert.EndsWith("195943_Prüfzertifikat_2_Detail.pdf", d2.Detail);
        Assert.EndsWith("195943_Prüfzertifikat_3.pdf", d3.Zertifikat);
        Assert.Equal(6, Directory.GetFiles(_ordner, "*.pdf").Length);
        IstPdf(d1.Zertifikat);
    }

    [Fact]
    public void Zaehlt_hoch_wenn_nur_die_Detaildatei_existiert()
    {
        File.WriteAllText(Path.Combine(_ordner, "195943_Prüfzertifikat_Detail.pdf"), "");
        var d = Dateinamen.FreieNamen(_ordner, "195943");
        Assert.EndsWith("195943_Prüfzertifikat_2.pdf", d.Zertifikat);
    }

    [Theory]
    [InlineData("12/34:56", "12_34_56")]
    [InlineData("  195943 ", "195943")]
    public void Ungueltige_Zeichen_im_Dateinamen_werden_ersetzt(string seriennummer, string erwartet)
    {
        Assert.Equal(erwartet, Dateinamen.Bereinigen(seriennummer));
    }

    [Fact]
    public void Ohne_Seriennummer_wird_abgelehnt()
    {
        Assert.Throws<ArgumentException>(() => Dateinamen.FreieNamen(_ordner, "  "));
    }

    /// <summary>
    /// Erzeugt die PDFs aus den echten Beispieldaten in den (git-ignorierten) Ordner <c>Zertifikate/</c>
    /// im Repository, damit sie angesehen werden können.
    /// </summary>
    [Fact]
    public void Beispiel_PDFs_aus_echten_Daten()
    {
        string? repo = null;
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "VQC_Kalibrierzertifikat.slnx"))) { repo = dir.FullName; break; }
        var quelle = repo is null ? null : Path.Combine(repo, "Beispiele", "Müller 01 mit Stengel.txt");
        if (quelle is null || !File.Exists(quelle)) { ausgabe.WriteLine("Übersprungen: Beispieldatei fehlt."); return; }

        var a = Auswerter.Auswerten(MessdateiLeser.Lesen(quelle), Toleranzparameter.Standard);
        var ziel = Path.Combine(repo!, "Zertifikate", "Testausgabe");
        foreach (var alt in Directory.Exists(ziel) ? Directory.GetFiles(ziel, "*.pdf") : []) File.Delete(alt);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var d = PdfErzeuger.Erzeugen(a, Kopf with { Seriennummer = "187713", Maschinentyp = "Amada VQC 12/20 (R1)" }, ziel);
        ausgabe.WriteLine($"PDFs in {sw.ElapsedMilliseconds} ms: {d.Zertifikat}, {d.Detail}");
        ausgabe.WriteLine($"Größen: {new FileInfo(d.Zertifikat).Length / 1024} KB / {new FileInfo(d.Detail).Length / 1024} KB");
        IstPdf(d.Zertifikat);
        IstPdf(d.Detail);
    }
}
