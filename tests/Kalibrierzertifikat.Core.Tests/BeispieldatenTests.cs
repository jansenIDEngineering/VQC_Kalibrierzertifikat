using Xunit.Abstractions;

namespace Kalibrierzertifikat.Core.Tests;

/// <summary>
/// Abgleich mit echten Messdaten aus dem Ordner <c>Beispiele/</c> (nicht im Git).
/// Fehlt eine Datei, wird der Test ohne Prüfung beendet und ein Hinweis ausgegeben.
/// </summary>
public class BeispieldatenTests(ITestOutputHelper ausgabe)
{
    private static string? Beispieldatei(string name)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "VQC_Kalibrierzertifikat.slnx")))
            {
                var pfad = Path.Combine(dir.FullName, "Beispiele", name);
                return File.Exists(pfad) ? pfad : null;
            }
        }
        return null;
    }

    /// <summary>
    /// Beispieldaten aus „Kalibrierzertifikat Vorlage.xlsx“, exportiert als .txt im Format der Quelldatei.
    /// Erwartete Werte = Excel-Ergebnisse (Blatt „Kalibrierprüfung“, Zeile 23).
    /// </summary>
    [Fact]
    public void Vorlage_ergibt_dieselben_Werte_wie_Excel()
    {
        var pfad = Beispieldatei("Vorlage Beispieldaten.txt");
        if (pfad is null) { ausgabe.WriteLine("Übersprungen: Beispiele/Vorlage Beispieldaten.txt fehlt."); return; }

        var datei = MessdateiLeser.Lesen(pfad);
        var a = Auswerter.Auswerten(datei, Toleranzparameter.Standard);

        Assert.Empty(datei.Fehler);
        Assert.Equal(new DateOnly(2026, 11, 30), datei.Pruefdatum);
        Assert.Equal(499_500, a.Gesamt.Anzahl);
        Assert.Equal(239_537, a.Gesamt.AnzahlOk);
        Assert.Equal(0.47955355355355356, a.Score, 15);
        Assert.Equal(3.4338767643643867E-2, a.Gesamt.Mittelwert, 13);
        Assert.Equal(6.8214716246285445E-2, a.Gesamt.Standardabweichung, 13);
        Assert.Equal(0.13370084384271946, a.ZweiSigma95, 12);
        Assert.False(a.Erfolgreich);
        Assert.Equal(0, a.AnzahlUnsicher);
    }

    /// <summary>
    /// Echte Ergebnisdatei. Erwartete Werte aus unabhängiger Nachrechnung (awk) bei der Anforderungsklärung.
    /// </summary>
    [Fact]
    public void Mueller_01_mit_Stengel()
    {
        var pfad = Beispieldatei("Müller 01 mit Stengel.txt");
        if (pfad is null) { ausgabe.WriteLine("Übersprungen: Beispiele/Müller 01 mit Stengel.txt fehlt."); return; }

        var datei = MessdateiLeser.Lesen(pfad);
        var a = Auswerter.Auswerten(datei, Toleranzparameter.Standard);

        Assert.Equal("Kalibrierblech_müllerBierman01 mit Stengel", datei.Zeichnung);
        Assert.Equal(new TimeOnly(16, 28), datei.Uhrzeit);
        Assert.Empty(datei.Fehler);
        Assert.Empty(datei.Hinweise);
        Assert.Equal(499_500, a.Gesamt.Anzahl);
        Assert.Equal(231_450, a.Gesamt.AnzahlOk);
        Assert.Equal(0.042387, a.Gesamt.Mittelwert, 6);
        Assert.Equal(0.071400, a.Gesamt.Standardabweichung, 6);
        Assert.Equal(49.9598, a.Gesamt.MinSollwert, 4);
        Assert.Equal(2289.8381, a.Gesamt.MaxSollwert, 4);
        Assert.False(a.Erfolgreich);
        Assert.Equal(0, a.AnzahlUnsicher);

        int[] erwarteteAnzahl =
        [
            9295, 25218, 36061, 46021, 49511, 53660, 54201, 47233, 44929,
            35596, 29113, 22383, 18349, 13246, 8921, 4421, 1126, 210, 6,
        ];
        Assert.Equal(erwarteteAnzahl, a.Bereiche.Select(b => b.Kennzahlen.Anzahl));
        Assert.Equal("bis 125", a.Bereiche[0].Bezeichnung);
        Assert.Equal("bis 2375", a.Bereiche[^1].Bezeichnung);

        foreach (var b in a.Bereiche)
            ausgabe.WriteLine($"{b.Bezeichnung,-9} n={b.Kennzahlen.Anzahl,6} OK={b.Kennzahlen.AnteilOk:P2} " +
                              $"Mittel={b.Kennzahlen.Mittelwert:0.00000} Std={b.Kennzahlen.Standardabweichung:0.00000}");
    }
}
