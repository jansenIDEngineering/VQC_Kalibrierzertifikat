using System.Globalization;
using Kalibrierzertifikat.Core;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using PdfSharp.Fonts;

namespace Kalibrierzertifikat.Pdf;

/// <summary>Gemeinsame Formatierung, Farben und Bausteine für beide PDFs.</summary>
internal static class Layout
{
    public static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    public const string Schrift = "Arial";

    public static readonly Color Dunkelblau = new(0x1B, 0x36, 0x6E);
    public static readonly Color Hellblau = new(0x00, 0xA9, 0xE0);
    public static readonly Color Gruen = new(0x1E, 0x7B, 0x34);
    public static readonly Color Rot = new(0xC0, 0x1C, 0x1C);
    public static readonly Color Grau = new(0x6B, 0x72, 0x80);
    public static readonly Color Hintergrund = new(0xEE, 0xF3, 0xF9);

    private static readonly object Sperre = new();
    private static bool _initialisiert;

    /// <summary>Schriften aus Windows verwenden (einmalig, vor der ersten PDF-Erzeugung).</summary>
    public static void Initialisieren()
    {
        lock (Sperre)
        {
            if (_initialisiert) return;
            if (GlobalFontSettings.FontResolver is null && OperatingSystem.IsWindows())
                GlobalFontSettings.UseWindowsFontsUnderWindows = true;
            _initialisiert = true;
        }
    }

    public static Document NeuesDokument(string titel, string betreff)
    {
        Initialisieren();
        var doc = new Document();
        doc.Info.Title = titel;
        doc.Info.Subject = betreff;
        doc.Info.Author = "VQC-Kalibrierzertifikat";

        var normal = doc.Styles[StyleNames.Normal]!;
        normal.Font.Name = Schrift;
        normal.Font.Size = 10;
        normal.ParagraphFormat.SpaceAfter = Unit.FromPoint(2);

        var h1 = doc.Styles[StyleNames.Heading1]!;
        h1.Font.Size = 18;
        h1.Font.Bold = true;
        h1.Font.Color = Dunkelblau;

        var h2 = doc.Styles[StyleNames.Heading2]!;
        h2.Font.Size = 11;
        h2.Font.Bold = true;
        h2.Font.Color = Dunkelblau;
        h2.ParagraphFormat.SpaceBefore = Unit.FromPoint(12);
        h2.ParagraphFormat.SpaceAfter = Unit.FromPoint(4);
        h2.ParagraphFormat.KeepWithNext = true;

        return doc;
    }

    public static Section NeueSeite(Document doc, Orientation ausrichtung = Orientation.Portrait)
    {
        var sec = doc.AddSection();
        var ps = doc.DefaultPageSetup.Clone();
        // Seitenmaße direkt setzen: MigraDoc tauscht bei Orientation.Landscape Breite/Höhe nicht zuverlässig.
        bool quer = ausrichtung == Orientation.Landscape;
        ps.Orientation = Orientation.Portrait;
        ps.PageWidth = Unit.FromCentimeter(quer ? 29.7 : 21.0);
        ps.PageHeight = Unit.FromCentimeter(quer ? 21.0 : 29.7);
        ps.TopMargin = Unit.FromCentimeter(1.5);
        ps.BottomMargin = Unit.FromCentimeter(2);
        ps.LeftMargin = Unit.FromCentimeter(2);
        ps.RightMargin = Unit.FromCentimeter(1.8);
        ps.FooterDistance = Unit.FromCentimeter(0.8);
        sec.PageSetup = ps;
        return sec;
    }

    /// <summary>Titelzeile mit Logo rechts.</summary>
    public static void Kopf(Section sec, string titel, string? untertitel = null)
    {
        var t = sec.AddTable();
        t.Borders.Visible = false;
        double breite = Nutzbreite(sec);
        t.AddColumn(Unit.FromCentimeter(breite - 5.6));
        t.AddColumn(Unit.FromCentimeter(5.6));
        var r = t.AddRow();
        r.VerticalAlignment = VerticalAlignment.Center;
        var p = r.Cells[0].AddParagraph(titel);
        p.Style = StyleNames.Heading1;
        if (untertitel is not null)
        {
            var u = r.Cells[0].AddParagraph(untertitel);
            u.Format.Font.Color = Grau;
            u.Format.Font.Size = 10;
        }
        var bild = r.Cells[1].AddImage(Logo.Base64);
        bild.Width = Unit.FromCentimeter(5.4);
        bild.LockAspectRatio = true;
        r.Cells[1].Format.Alignment = ParagraphAlignment.Right;

        var linie = sec.AddParagraph();
        linie.Format.Borders.Bottom.Width = Unit.FromPoint(1.5);
        linie.Format.Borders.Bottom.Color = Hellblau;
        linie.Format.SpaceAfter = Unit.FromPoint(10);
        linie.Format.Font.Size = 2;
    }

    public static void Fusszeile(Section sec, string links)
    {
        var p = sec.Footers.Primary.AddParagraph();
        p.Format.Font.Size = 8;
        p.Format.Font.Color = Grau;
        p.Format.Borders.Top.Width = Unit.FromPoint(0.5);
        p.Format.Borders.Top.Color = Grau;
        p.Format.TabStops.AddTabStop(Unit.FromCentimeter(Nutzbreite(sec)), TabAlignment.Right);
        p.AddText(links);
        p.AddTab();
        p.AddText("Seite ");
        p.AddPageField();
        p.AddText(" von ");
        p.AddNumPagesField();
    }

    public static double Nutzbreite(Section sec)
    {
        var ps = sec.PageSetup;
        return ps.PageWidth.Centimeter - ps.LeftMargin.Centimeter - ps.RightMargin.Centimeter;
    }

    /// <summary>Zweispaltige Tabelle „Bezeichnung: Wert“ ohne Rahmen.</summary>
    public static Table Wertetabelle(Section sec, double bezeichnungCm, double wertCm, double? zusatzCm = null)
    {
        var t = sec.AddTable();
        t.Borders.Visible = false;
        t.AddColumn(Unit.FromCentimeter(bezeichnungCm));
        t.AddColumn(Unit.FromCentimeter(wertCm));
        if (zusatzCm is { } z) t.AddColumn(Unit.FromCentimeter(z));
        t.TopPadding = Unit.FromPoint(1.5);
        t.BottomPadding = Unit.FromPoint(1.5);
        return t;
    }

    public static Row Zeile(Table t, string bezeichnung, string wert, string? zusatz = null, bool fett = false)
    {
        var r = t.AddRow();
        r.Cells[0].AddParagraph(bezeichnung);
        var p = r.Cells[1].AddParagraph(wert);
        p.Format.Font.Bold = fett;
        if (zusatz is not null && t.Columns.Count > 2)
            r.Cells[2].AddParagraph(zusatz);
        return r;
    }

    // ---------- Zahlenformate ----------

    public static string Mm(double wert, int stellen = 4) =>
        double.IsNaN(wert) ? "–" : wert.ToString("F" + stellen, De);

    public static string Prozent(double anteil, int stellen = 2) =>
        (anteil * 100).ToString("F" + stellen, De) + Nbsp + "%";

    public static string Ganzzahl(int wert) => wert.ToString("N0", De);

    public static string Zahl(double wert) => wert.ToString("0.###", De);

    public static string Datum(DateOnly d) => d.ToString("dd.MM.yyyy", De);

    public static string Leer(string text) => string.IsNullOrWhiteSpace(text) ? "–" : text.Trim();

    // ---------- Texte ----------

    public const string PruefaufgabeText =
        "Lochrasterblech mit 40 × 25 Löchern, Rasterabstand 50 mm, Lochdurchmesser 10 mm.\n" +
        "Messung aller möglichen Kombinationen von Lochmittelpunktabständen untereinander und " +
        "Vergleich mit Messung mittels Koordinatenmessmaschine Zeiss ACCURA II.";

    /// <summary>Geschütztes Leerzeichen (kein Zeilenumbruch, z. B. vor Einheiten).</summary>
    private const char Nbsp = ' ';

    public static string ErlaubteAbweichungText(Toleranzparameter p) =>
        $"{Prozent(p.Grenze, 0)} (VDI/VDE 2617) der gemessenen Werte müssen weniger vom Sollwert abweichen " +
        $"als die zugesicherte Längenmessabweichung von ±{Nbsp}({Zahl(p.KonstanteVqc)}{Nbsp}+{Nbsp}L/{Zahl(p.LaengenfaktorVqc)}){Nbsp}µm " +
        $"abzüglich der Unsicherheit der Sollmaße von ±{Nbsp}({Zahl(p.KonstanteKmm)}{Nbsp}+{Nbsp}L/{Zahl(p.LaengenfaktorKmm)}){Nbsp}µm " +
        "(L = Sollwert in mm).";

    public static void Status(Paragraph p, Auswertung a, double groesse = 12)
    {
        var f = p.AddFormattedText(a.Erfolgreich ? "Erfolgreich" : "Nicht erfolgreich");
        f.Bold = true;
        f.Size = groesse;
        f.Color = a.Erfolgreich ? Gruen : Rot;
    }
}
