namespace Kalibrierzertifikat.Core;

/// <summary>
/// Geometrie des Kalibrierblechs (Lochrasterblech) und Zuordnung von Sollwerten zu Nennmaßen.
/// Das Nennmaß ist der theoretische Abstand zweier Lochmittelpunkte auf dem idealen Raster:
/// <c>Raster · √(i² + j²)</c> mit 0 ≤ i &lt; LoecherX, 0 ≤ j &lt; LoecherY.
/// </summary>
public sealed class Lochraster
{
    /// <summary>
    /// Ab diesem Anteil des halben Abstands zum Nachbar-Nennmaß gilt eine Zuordnung als unsicher.
    /// 0 = Sollwert liegt genau auf dem Nennmaß, 1 = genau in der Mitte zwischen zwei Nennmaßen.
    /// </summary>
    public const double UnsicherAb = 0.8;

    private readonly double[] _nennmasse;

    public Lochraster(int loecherX = 40, int loecherY = 25, double rasterMm = 50)
    {
        if (loecherX < 1 || loecherY < 1 || loecherX * loecherY < 2 || !(rasterMm > 0))
            throw new ArgumentException("Ungültige Rastergeometrie.");
        LoecherX = loecherX;
        LoecherY = loecherY;
        RasterMm = rasterMm;

        var quadrate = new SortedSet<int>();
        for (int i = 0; i < loecherX; i++)
            for (int j = 0; j < loecherY; j++)
                if (i + j > 0) quadrate.Add(i * i + j * j);
        _nennmasse = quadrate.Select(q => rasterMm * Math.Sqrt(q)).ToArray();
    }

    /// <summary>Standardblech: 40 × 25 Löcher, Raster 50 mm.</summary>
    public static Lochraster Standard { get; } = new();

    public int LoecherX { get; }
    public int LoecherY { get; }
    public double RasterMm { get; }

    /// <summary>Anzahl aller Lochpaare (= erwartete Anzahl Messwerte).</summary>
    public int AnzahlPaare => LoecherX * LoecherY * (LoecherX * LoecherY - 1) / 2;

    /// <summary>Alle möglichen Nennmaße, aufsteigend.</summary>
    public IReadOnlyList<double> Nennmasse => _nennmasse;

    /// <summary>Ordnet einen Sollwert dem nächstgelegenen Nennmaß zu.</summary>
    /// <returns>
    /// Nennmaß und Unsicherheit (0 … 1): Abstand zum Nennmaß relativ zum halben Abstand zum
    /// Nachbar-Nennmaß auf derselben Seite. Werte ab <see cref="UnsicherAb"/> gelten als unsicher.
    /// Liegt der Sollwert außerhalb aller Nennmaße, wird der Abstand zum Rand mit dem Abstand
    /// zum inneren Nachbarn verglichen (Unsicherheit kann dann > 1 sein).
    /// </returns>
    public (double Nennmass, double Unsicherheit) Zuordnen(double sollwert)
    {
        var n = _nennmasse;
        int idx = Array.BinarySearch(n, sollwert);
        if (idx >= 0) return (n[idx], 0);

        int oben = ~idx;        // erstes Nennmaß > Sollwert
        int unten = oben - 1;   // letztes Nennmaß < Sollwert

        if (unten < 0)
            return (n[0], (n[0] - sollwert) / ((n[1] - n[0]) / 2));
        if (oben >= n.Length)
            return (n[^1], (sollwert - n[^1]) / ((n[^1] - n[^2]) / 2));

        double halb = (n[oben] - n[unten]) / 2;
        double abstandUnten = sollwert - n[unten];
        double abstandOben = n[oben] - sollwert;
        return abstandUnten <= abstandOben
            ? (n[unten], abstandUnten / halb)
            : (n[oben], abstandOben / halb);
    }
}
