namespace Kalibrierzertifikat.Core.Tests;

public class AuswerterTests
{
    private static Messdatei Datei(params Messwert[] werte) => new()
    {
        Dateipfad = "test.txt",
        Zeichnung = "Test",
        Pruefdatum = new DateOnly(2026, 11, 30),
        Uhrzeit = new TimeOnly(12, 0),
        Messwerte = werte,
        Fehler = [],
        Hinweise = [],
    };

    private static Messwert W(double soll, double abw) => new(soll, soll + abw, abw);

    [Theory]
    // Referenzwerte aus Excel-Spalte G der Vorlage
    [InlineData(49.959839, 2.8632663983333334E-2)]
    [InlineData(49.965942, 2.86327657E-2)]
    // Handrechnung: (30 + 250/50 − 2,2 − 250/300) / 1000
    [InlineData(250.0, 0.031966666666666667)]
    public void Zulaessige_Abweichung_entspricht_Excel(double soll, double erwartet)
    {
        Assert.Equal(erwartet, Toleranzparameter.Standard.ZulaessigeAbweichung(soll), 15);
    }

    [Fact]
    public void Grenzwert_genau_auf_Toleranz_ist_OK()
    {
        double g = Toleranzparameter.Standard.ZulaessigeAbweichung(250);
        var a = Auswerter.Auswerten(Datei(W(250, g), W(250, -g), W(250, g * 1.0001)), Toleranzparameter.Standard);

        Assert.Equal([true, true, false], a.Ok);
        Assert.Equal(2, a.Gesamt.AnzahlOk);
    }

    [Fact]
    public void Score_und_Status_nach_Grenze()
    {
        // 19 von 20 OK = 95 % → genau auf der Grenze = erfolgreich
        var werte = Enumerable.Repeat(W(100, 0.001), 19).Append(W(100, 1)).ToArray();
        var a = Auswerter.Auswerten(Datei(werte), Toleranzparameter.Standard);
        Assert.Equal(0.95, a.Score, 12);
        Assert.True(a.Erfolgreich);
        Assert.Equal("Erfolgreich", a.Status);

        var strenger = Toleranzparameter.Standard with { Grenze = 0.96 };
        Assert.False(Auswerter.Auswerten(Datei(werte), strenger).Erfolgreich);
    }

    [Fact]
    public void Statistik_wie_Excel_STDEV_S()
    {
        var a = Auswerter.Auswerten(Datei(W(100, 0.01), W(100, 0.02), W(100, 0.03), W(100, 0.06)),
            Toleranzparameter.Standard);
        Assert.Equal(0.03, a.Gesamt.Mittelwert, 15);
        // STDEV.S(0,01;0,02;0,03;0,06) = 0,0216024689946929
        Assert.Equal(0.0216024689946929, a.Gesamt.Standardabweichung, 14);
        Assert.Equal(1.96 * a.Gesamt.Standardabweichung, a.ZweiSigma95, 15);
    }

    [Fact]
    public void Bereiche_nach_Nennmass_Grenzwert_gehoert_nach_unten()
    {
        // 250,0083 und 249,99 → Nennmaß 250 → "bis 250" (Grenze gehört zum unteren Bereich)
        // 254,96 → Nennmaß 254,95 (50·√26) → "bis 375"
        var a = Auswerter.Auswerten(
            Datei(W(250.0083, 0), W(249.99, 0), W(254.96, 0), W(49.96, 0)),
            Toleranzparameter.Standard);

        Assert.Collection(a.Bereiche,
            b => { Assert.Equal("bis 125", b.Bezeichnung); Assert.Equal(1, b.Kennzahlen.Anzahl); },
            b => { Assert.Equal("bis 250", b.Bezeichnung); Assert.Equal(2, b.Kennzahlen.Anzahl); },
            b => { Assert.Equal("bis 375", b.Bezeichnung); Assert.Equal(1, b.Kennzahlen.Anzahl); });
    }

    [Fact]
    public void Ungueltige_Parameter_werden_abgelehnt()
    {
        var d = Datei(W(100, 0));
        Assert.Throws<ArgumentException>(() =>
            Auswerter.Auswerten(d, Toleranzparameter.Standard with { LaengenfaktorVqc = 0 }));
        Assert.Throws<ArgumentException>(() =>
            Auswerter.Auswerten(d, Toleranzparameter.Standard with { Grenze = 1.5 }));
    }
}
