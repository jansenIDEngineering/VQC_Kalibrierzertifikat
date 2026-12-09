namespace Kalibrierzertifikat.Core;

/// <summary>Pfade der beiden PDF-Dateien einer Auswertung.</summary>
public sealed record Ausgabedateien(string Zertifikat, string Detail);

/// <summary>
/// Bildet die Dateinamen <c>&lt;Seriennummer&gt;_Prüfzertifikat.pdf</c> und
/// <c>&lt;Seriennummer&gt;_Prüfzertifikat_Detail.pdf</c>. Existiert eine der beiden Dateien bereits,
/// wird für beide hochgezählt: <c>…_Prüfzertifikat_2.pdf</c> / <c>…_Prüfzertifikat_2_Detail.pdf</c>.
/// </summary>
public static class Dateinamen
{
    public static Ausgabedateien FreieNamen(string ordner, string seriennummer)
    {
        var basis = Bereinigen(seriennummer);
        if (basis.Length == 0)
            throw new ArgumentException("Für den Dateinamen wird eine Seriennummer benötigt.", nameof(seriennummer));

        for (int nr = 1; ; nr++)
        {
            string zusatz = nr == 1 ? "" : $"_{nr}";
            var dateien = new Ausgabedateien(
                Path.Combine(ordner, $"{basis}_Prüfzertifikat{zusatz}.pdf"),
                Path.Combine(ordner, $"{basis}_Prüfzertifikat{zusatz}_Detail.pdf"));
            if (!File.Exists(dateien.Zertifikat) && !File.Exists(dateien.Detail))
                return dateien;
        }
    }

    /// <summary>Entfernt Zeichen, die in Windows-Dateinamen nicht erlaubt sind.</summary>
    public static string Bereinigen(string text)
    {
        var ungueltig = Path.GetInvalidFileNameChars().Concat(['<', '>', ':', '"', '/', '\\', '|', '?', '*']).ToHashSet();
        var zeichen = text.Trim().Select(c => ungueltig.Contains(c) ? '_' : c).ToArray();
        return new string(zeichen).Trim(' ', '.');
    }
}
