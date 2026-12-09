namespace Kalibrierzertifikat.Core;

/// <summary>Vom Bediener eingegebene Angaben für das Zertifikat.</summary>
public sealed record Kopfdaten
{
    public string Maschinentyp { get; init; } = "";
    public string Artikelnummer { get; init; } = "";
    public string Seriennummer { get; init; } = "";
    public string Kalibrierblechnummer { get; init; } = "";
    public string Pruefer { get; init; } = "";
    public string Hinweis1 { get; init; } = "Maschine VQC12/20 / 125";
    public string Hinweis2 { get; init; } = "Auflage wie bei Kalibrierung (W000)";

    /// <summary>Datum der Zertifikatserstellung (unten im Zertifikat).</summary>
    public DateOnly Erstellungsdatum { get; init; } = DateOnly.FromDateTime(DateTime.Today);
}
