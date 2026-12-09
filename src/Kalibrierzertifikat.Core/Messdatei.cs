namespace Kalibrierzertifikat.Core;

/// <summary>Ein gemessener Lochmittelpunktabstand. Alle Werte in mm.</summary>
/// <param name="Sollwert">Referenzabstand (Koordinatenmessmaschine).</param>
/// <param name="Istwert">Von der VQC gemessener Abstand.</param>
/// <param name="Abweichung">Istwert − Sollwert, wie in der Quelldatei angegeben.</param>
public readonly record struct Messwert(double Sollwert, double Istwert, double Abweichung);

/// <summary>Eine Zeile der Quelldatei, die nicht gelesen werden konnte.</summary>
/// <param name="Zeile">Zeilennummer in der Datei (1 = Kopfzeile).</param>
/// <param name="Grund">Beschreibung des Fehlers.</param>
/// <param name="Inhalt">Der Zeileninhalt (gekürzt).</param>
public sealed record Lesefehler(int Zeile, string Grund, string Inhalt);

/// <summary>Inhalt einer eingelesenen Ergebnisdatei der VQC-Kalibriermessung.</summary>
public sealed class Messdatei
{
    public required string Dateipfad { get; init; }

    /// <summary>Inhalt der Spalte „Zeichnung“ (gleich in allen Zeilen).</summary>
    public required string Zeichnung { get; init; }

    /// <summary>Prüfdatum aus der Spalte „Pruefdatum“.</summary>
    public required DateOnly Pruefdatum { get; init; }

    /// <summary>Uhrzeit aus der Spalte „Uhrzeit“.</summary>
    public required TimeOnly Uhrzeit { get; init; }

    public required IReadOnlyList<Messwert> Messwerte { get; init; }

    /// <summary>Zeilen, die übersprungen wurden.</summary>
    public required IReadOnlyList<Lesefehler> Fehler { get; init; }

    /// <summary>Hinweise, z. B. wenn Zeichnung oder Datum zwischen den Zeilen wechseln.</summary>
    public required IReadOnlyList<string> Hinweise { get; init; }
}
