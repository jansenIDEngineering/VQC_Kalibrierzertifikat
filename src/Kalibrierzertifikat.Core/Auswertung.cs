namespace Kalibrierzertifikat.Core;

/// <summary>Kennzahlen einer Gruppe von Messwerten.</summary>
/// <param name="Anzahl">Anzahl der Messwerte.</param>
/// <param name="AnzahlOk">Anzahl der Werte innerhalb der zulässigen Abweichung.</param>
/// <param name="Mittelwert">Mittelwert der Abweichung in mm.</param>
/// <param name="Standardabweichung">Stichproben-Standardabweichung der Abweichung in mm (Excel STDEV.S); NaN bei weniger als 2 Werten.</param>
/// <param name="MinSollwert">Kleinster Sollwert in mm.</param>
/// <param name="MaxSollwert">Größter Sollwert in mm.</param>
public sealed record Kennzahlen(
    int Anzahl,
    int AnzahlOk,
    double Mittelwert,
    double Standardabweichung,
    double MinSollwert,
    double MaxSollwert)
{
    /// <summary>Anteil der Werte innerhalb der zulässigen Abweichung (0 … 1).</summary>
    public double AnteilOk => Anzahl == 0 ? 0 : (double)AnzahlOk / Anzahl;
}

/// <summary>Auswertung eines Nennmaßbereichs, z. B. „bis 250“ = Nennmaß über 125 bis einschließlich 250 mm.</summary>
public sealed record Bereichsergebnis(double VonMm, double BisMm, Kennzahlen Kennzahlen)
{
    public string Bezeichnung => $"bis {BisMm:0.##}";
}

/// <summary>Ein Sollwert, dessen Zuordnung zu einem Nennmaß unsicher ist.</summary>
public sealed record UnsichereZuordnung(int Index, double Sollwert, double Nennmass, double Unsicherheit);

/// <summary>Ergebnis der Auswertung einer Messdatei.</summary>
public sealed class Auswertung
{
    public required Messdatei Messdatei { get; init; }
    public required Toleranzparameter Parameter { get; init; }

    /// <summary>Gesamtergebnis über alle Messwerte.</summary>
    public required Kennzahlen Gesamt { get; init; }

    /// <summary>Ergebnis je Nennmaßbereich (nur Bereiche mit Werten).</summary>
    public required IReadOnlyList<Bereichsergebnis> Bereiche { get; init; }

    /// <summary>OK-Kennzeichen je Messwert (gleiche Reihenfolge wie <see cref="Messdatei.Messwerte"/>).</summary>
    public required IReadOnlyList<bool> Ok { get; init; }

    /// <summary>Anzahl der Sollwerte mit unsicherer Nennmaß-Zuordnung.</summary>
    public required int AnzahlUnsicher { get; init; }

    /// <summary>Die unsichersten Zuordnungen (höchstens 20), absteigend nach Unsicherheit.</summary>
    public required IReadOnlyList<UnsichereZuordnung> UnsichereBeispiele { get; init; }

    /// <summary>Score = Anteil der Werte innerhalb der zulässigen Abweichung (0 … 1).</summary>
    public double Score => Gesamt.AnteilOk;

    /// <summary>True, wenn der Score die Grenze erreicht („Erfolgreich“).</summary>
    public bool Erfolgreich => Score >= Parameter.Grenze;

    /// <summary>1,96-faches der Standardabweichung in mm (nur informativ).</summary>
    public double ZweiSigma95 => 1.96 * Gesamt.Standardabweichung;

    public string Status => Erfolgreich ? "Erfolgreich" : "Nicht erfolgreich";
}
