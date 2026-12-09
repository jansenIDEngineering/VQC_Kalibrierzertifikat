using System.Text;

namespace Kalibrierzertifikat.Core.Tests;

public class MessdateiLeserTests
{
    private const string Kopf = "Zeichnung;Pruefdatum;Uhrzeit;Sollwert;Istwert;Abw.";

    private static Messdatei LeseText(string text) =>
        MessdateiLeser.Lesen(new StringReader(text), "test.txt");

    [Fact]
    public void Liest_Kopfdaten_und_Werte_mit_Dezimalkomma()
    {
        var datei = LeseText(
            Kopf + "\r\n" +
            "Kalibrierblech_müller01;30.11.2026;16:28;1350,023438;1350,178956;0,155518\r\n" +
            "Kalibrierblech_müller01;30.11.2026;16:28;49,989014;49,986816;-0,002197\r\n");

        Assert.Equal("Kalibrierblech_müller01", datei.Zeichnung);
        Assert.Equal(new DateOnly(2026, 11, 30), datei.Pruefdatum);
        Assert.Equal(new TimeOnly(16, 28), datei.Uhrzeit);
        Assert.Equal(2, datei.Messwerte.Count);
        Assert.Equal(new Messwert(1350.023438, 1350.178956, 0.155518), datei.Messwerte[0]);
        Assert.Equal(-0.002197, datei.Messwerte[1].Abweichung);
        Assert.Empty(datei.Fehler);
        Assert.Empty(datei.Hinweise);
    }

    [Fact]
    public void Liest_Windows1252_Umlaute_aus_Datei()
    {
        var pfad = Path.GetTempFileName();
        try
        {
            var text = Kopf + "\r\nBlech_müller;01.12.2026;08:05;50,0;50,01;0,01\r\n";
            File.WriteAllBytes(pfad, MessdateiLeser.Kodierung.GetBytes(text));

            var datei = MessdateiLeser.Lesen(pfad);

            Assert.Equal("Blech_müller", datei.Zeichnung);
            Assert.Single(datei.Messwerte);
        }
        finally { File.Delete(pfad); }
    }

    [Fact]
    public void Meldet_fehlerhafte_Zeilen_mit_Zeilennummer_und_liest_den_Rest()
    {
        var datei = LeseText(
            Kopf + "\n" +
            "Z;30.11.2026;16:28;100,0;100,1;0,1\n" +
            "Z;30.11.2026;16:28;abc;100,1;0,1\n" +
            "Z;30.11.2026;16:28;100,0\n" +
            "\n" +
            "Z;30.11.2026;16:28;200,0;200,1;0,1\n");

        Assert.Equal(2, datei.Messwerte.Count);
        Assert.Collection(datei.Fehler,
            f => { Assert.Equal(3, f.Zeile); Assert.Contains("Sollwert", f.Grund); },
            f => { Assert.Equal(4, f.Zeile); Assert.Contains("Spalten", f.Grund); });
    }

    [Fact]
    public void Gibt_Hinweis_wenn_Zeichnung_wechselt()
    {
        var datei = LeseText(Kopf + "\nA;30.11.2026;16:28;1;1;0\nB;30.11.2026;16:28;1;1;0\n");
        Assert.Contains(datei.Hinweise, h => h.Contains("Zeichnung"));
        Assert.Equal("A", datei.Zeichnung);
    }

    [Fact]
    public void Lehnt_falsche_Kopfzeile_ab()
    {
        var ex = Assert.Throws<MessdateiException>(() => LeseText("A;B;C\n1;2;3\n"));
        Assert.Contains("Kopfzeile", ex.Message);
    }

    [Fact]
    public void Lehnt_Datei_ohne_Messwerte_ab()
    {
        Assert.Throws<MessdateiException>(() => LeseText(Kopf + "\n"));
        Assert.Throws<MessdateiException>(() => LeseText(""));
    }
}
