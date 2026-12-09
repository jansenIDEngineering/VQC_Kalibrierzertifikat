namespace Kalibrierzertifikat.Core;

/// <summary>Berechnet Toleranz, OK-Anteil (Score), Statistik und Nennmaßbereiche wie die bisherige Excel-Auswertung.</summary>
public static class Auswerter
{
    /// <summary>Breite der Nennmaßbereiche in mm.</summary>
    public const double Bereichsbreite = 125;

    private const int MaxBeispiele = 20;

    public static Auswertung Auswerten(Messdatei datei, Toleranzparameter parameter, Lochraster? raster = null)
    {
        parameter.Pruefen();
        raster ??= Lochraster.Standard;
        var werte = datei.Messwerte;
        int n = werte.Count;
        if (n == 0) throw new ArgumentException("Keine Messwerte vorhanden.", nameof(datei));

        var ok = new bool[n];
        var bereichIndex = new int[n];
        var unsicher = new List<UnsichereZuordnung>();
        int anzahlUnsicher = 0;
        int maxBereich = 0;

        for (int k = 0; k < n; k++)
        {
            var w = werte[k];
            ok[k] = Math.Abs(w.Abweichung) <= parameter.ZulaessigeAbweichung(w.Sollwert);

            var (nennmass, unsicherheit) = raster.Zuordnen(w.Sollwert);
            if (unsicherheit >= Lochraster.UnsicherAb)
            {
                anzahlUnsicher++;
                unsicher.Add(new UnsichereZuordnung(k, w.Sollwert, nennmass, unsicherheit));
                if (unsicher.Count > 4 * MaxBeispiele)
                    Kuerzen(unsicher);
            }

            // Nennmaß genau auf der Grenze gehört zum unteren Bereich ("bis 250" enthält 250).
            int b = Math.Max(0, (int)Math.Ceiling(nennmass / Bereichsbreite - 1e-9) - 1);
            bereichIndex[k] = b;
            if (b > maxBereich) maxBereich = b;
        }
        Kuerzen(unsicher);

        var gesamt = Berechne(werte, ok, Enumerable.Range(0, n));

        var bereiche = new List<Bereichsergebnis>();
        var gruppen = Enumerable.Range(0, n).GroupBy(k => bereichIndex[k]).OrderBy(g => g.Key);
        foreach (var g in gruppen)
        {
            bereiche.Add(new Bereichsergebnis(
                g.Key * Bereichsbreite,
                (g.Key + 1) * Bereichsbreite,
                Berechne(werte, ok, g)));
        }

        return new Auswertung
        {
            Messdatei = datei,
            Parameter = parameter,
            Gesamt = gesamt,
            Bereiche = bereiche,
            Ok = ok,
            AnzahlUnsicher = anzahlUnsicher,
            UnsichereBeispiele = unsicher,
        };
    }

    private static void Kuerzen(List<UnsichereZuordnung> liste)
    {
        liste.Sort((a, b) => b.Unsicherheit.CompareTo(a.Unsicherheit));
        if (liste.Count > MaxBeispiele) liste.RemoveRange(MaxBeispiele, liste.Count - MaxBeispiele);
    }

    private static Kennzahlen Berechne(IReadOnlyList<Messwert> werte, bool[] ok, IEnumerable<int> indizes)
    {
        int anzahl = 0, anzahlOk = 0;
        double summe = 0, min = double.MaxValue, max = double.MinValue;
        foreach (int k in indizes)
        {
            var w = werte[k];
            anzahl++;
            if (ok[k]) anzahlOk++;
            summe += w.Abweichung;
            if (w.Sollwert < min) min = w.Sollwert;
            if (w.Sollwert > max) max = w.Sollwert;
        }
        double mittel = summe / anzahl;

        // Zweiter Durchlauf für numerisch stabile Standardabweichung (wie Excel STDEV.S).
        double quadratsumme = 0;
        foreach (int k in indizes)
        {
            double d = werte[k].Abweichung - mittel;
            quadratsumme += d * d;
        }
        double std = anzahl > 1 ? Math.Sqrt(quadratsumme / (anzahl - 1)) : double.NaN;

        return new Kennzahlen(anzahl, anzahlOk, mittel, std, min, max);
    }
}
