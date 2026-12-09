using System.Globalization;
using System.Text;

namespace Kalibrierzertifikat.Core;

/// <summary>
/// Liest die Ergebnisdatei der VQC-Kalibriermessung.
/// Format: Windows-1252, Semikolon-getrennt, Dezimalkomma, Kopfzeile
/// <c>Zeichnung;Pruefdatum;Uhrzeit;Sollwert;Istwert;Abw.</c>
/// </summary>
public static class MessdateiLeser
{
    public static readonly string[] ErwarteteSpalten =
        ["Zeichnung", "Pruefdatum", "Uhrzeit", "Sollwert", "Istwert", "Abw."];

    private const int MaxFehler = 100;

    private static readonly NumberFormatInfo Zahlenformat = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = ".",
        NegativeSign = "-",
    };

    private static readonly string[] Datumsformate = ["dd.MM.yyyy", "d.M.yyyy", "dd.MM.yy"];
    private static readonly string[] Zeitformate = ["HH:mm", "H:mm", "HH:mm:ss", "H:mm:ss"];

    static MessdateiLeser()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public static Encoding Kodierung => Encoding.GetEncoding(1252);

    public static Messdatei Lesen(string pfad, CancellationToken abbruch = default)
    {
        using var stream = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite,
            bufferSize: 1 << 16, FileOptions.SequentialScan);
        using var reader = new StreamReader(stream, Kodierung, detectEncodingFromByteOrderMarks: true);
        return Lesen(reader, pfad, abbruch);
    }

    public static Messdatei Lesen(TextReader reader, string dateipfad, CancellationToken abbruch = default)
    {
        var kopf = reader.ReadLine()
                   ?? throw new MessdateiException("Die Datei ist leer.");
        PruefeKopfzeile(kopf);

        var messwerte = new List<Messwert>(500_000);
        var fehler = new List<Lesefehler>();
        var hinweise = new List<string>();
        int fehlerGesamt = 0;

        string? zeichnung = null, datumText = null, zeitText = null;
        bool zeichnungWechselt = false, datumWechselt = false;

        int zeilenNr = 1;
        string? zeile;
        while ((zeile = reader.ReadLine()) is not null)
        {
            zeilenNr++;
            if ((zeilenNr & 0xFFFF) == 0) abbruch.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(zeile)) continue;

            var teile = zeile.Split(';');
            if (teile.Length < 6)
            {
                Melde($"Nur {teile.Length} statt 6 Spalten");
                continue;
            }

            if (!LeseZahl(teile[3], out var soll)) { Melde("Sollwert ist keine Zahl"); continue; }
            if (!LeseZahl(teile[4], out var ist)) { Melde("Istwert ist keine Zahl"); continue; }
            if (!LeseZahl(teile[5], out var abw)) { Melde("Abweichung ist keine Zahl"); continue; }

            if (zeichnung is null)
            {
                zeichnung = teile[0].Trim();
                datumText = teile[1].Trim();
                zeitText = teile[2].Trim();
            }
            else
            {
                zeichnungWechselt |= !string.Equals(zeichnung, teile[0].Trim(), StringComparison.Ordinal);
                datumWechselt |= !string.Equals(datumText, teile[1].Trim(), StringComparison.Ordinal);
            }

            messwerte.Add(new Messwert(soll, ist, abw));

            void Melde(string grund)
            {
                fehlerGesamt++;
                if (fehler.Count < MaxFehler)
                    fehler.Add(new Lesefehler(zeilenNr, grund, zeile.Length > 120 ? zeile[..120] + "…" : zeile));
            }
        }

        if (messwerte.Count == 0)
            throw new MessdateiException("Die Datei enthält keine lesbaren Messwerte.");

        if (fehlerGesamt > fehler.Count)
            hinweise.Add($"Insgesamt {fehlerGesamt} fehlerhafte Zeilen, die ersten {fehler.Count} sind aufgeführt.");
        if (zeichnungWechselt)
            hinweise.Add("Die Spalte „Zeichnung“ ist nicht in allen Zeilen gleich. Verwendet wird der Wert der ersten Zeile.");
        if (datumWechselt)
            hinweise.Add("Das Prüfdatum ist nicht in allen Zeilen gleich. Verwendet wird der Wert der ersten Zeile.");

        if (!DateOnly.TryParseExact(datumText, Datumsformate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var datum))
            throw new MessdateiException($"Prüfdatum „{datumText}“ ist kein gültiges Datum (erwartet TT.MM.JJJJ).");
        TimeOnly.TryParseExact(zeitText, Zeitformate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var uhrzeit);

        return new Messdatei
        {
            Dateipfad = dateipfad,
            Zeichnung = zeichnung!,
            Pruefdatum = datum,
            Uhrzeit = uhrzeit,
            Messwerte = messwerte,
            Fehler = fehler,
            Hinweise = hinweise,
        };
    }

    private static void PruefeKopfzeile(string kopf)
    {
        var spalten = kopf.TrimStart('﻿').Split(';').Select(s => s.Trim()).ToArray();
        bool passt = spalten.Length >= ErwarteteSpalten.Length
                     && ErwarteteSpalten.Select((s, i) => string.Equals(s, spalten[i], StringComparison.OrdinalIgnoreCase)).All(x => x);
        if (!passt)
            throw new MessdateiException(
                $"Unbekanntes Dateiformat. Erwartete Kopfzeile: „{string.Join(';', ErwarteteSpalten)}“, gefunden: „{kopf}“.");
    }

    private static bool LeseZahl(string text, out double wert) =>
        double.TryParse(text.AsSpan().Trim(), NumberStyles.Float, Zahlenformat, out wert) && double.IsFinite(wert);
}

/// <summary>Die Datei kann nicht als Messdatei gelesen werden.</summary>
public sealed class MessdateiException(string meldung) : Exception(meldung);
