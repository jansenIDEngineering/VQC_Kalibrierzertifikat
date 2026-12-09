using Kalibrierzertifikat.Core;
using MigraDoc.DocumentObjectModel;

namespace Kalibrierzertifikat.Pdf;

/// <summary>Das eigentliche Kalibrierzertifikat (eine Seite), aufgebaut wie das Excel-Blatt „Bericht“.</summary>
internal static class ZertifikatPdf
{
    public static Document Erstellen(Auswertung a, Kopfdaten k)
    {
        var doc = Layout.NeuesDokument("VQC-Kalibrierzertifikat", $"Seriennummer {k.Seriennummer}");
        var sec = Layout.NeueSeite(doc);
        Layout.Fusszeile(sec, $"VQC-Kalibrierzertifikat · Seriennummer {Layout.Leer(k.Seriennummer)}");
        Layout.Kopf(sec, "VQC-Kalibrierzertifikat");
        double breite = Layout.Nutzbreite(sec);

        // Maschine
        var t = Layout.Wertetabelle(sec, 4.4, 5.6, breite - 10);
        Layout.Zeile(t, "Maschinentyp:", Layout.Leer(k.Maschinentyp), fett: true);
        Layout.Zeile(t, "Artikelnummer:", Layout.Leer(k.Artikelnummer), k.Hinweis1);
        Layout.Zeile(t, "Seriennummer:", Layout.Leer(k.Seriennummer), k.Hinweis2, fett: true);
        Layout.Zeile(t, "Kalibrierblech-Nr.:", Layout.Leer(k.Kalibrierblechnummer));
        Layout.Zeile(t, "Prüfdatum:", Layout.Datum(a.Messdatei.Pruefdatum));

        sec.AddParagraph("Prüfaufgabe:", StyleNames.Heading2);
        sec.AddParagraph(Layout.PruefaufgabeText);

        sec.AddParagraph("Erlaubte Abweichung:", StyleNames.Heading2);
        sec.AddParagraph(Layout.ErlaubteAbweichungText(a.Parameter));

        // Ergebnis
        sec.AddParagraph("Ergebnis:", StyleNames.Heading2);
        var e = Layout.Wertetabelle(sec, 10.5, breite - 10.5);
        Layout.Zeile(e, "Anzahl der betrachteten Maße:", Layout.Ganzzahl(a.Gesamt.Anzahl));
        Layout.Zeile(e, "Mittelwert der Abweichung [mm]:", Layout.Mm(a.Gesamt.Mittelwert));
        Layout.Zeile(e, "Standardabweichung [mm]:", Layout.Mm(a.Gesamt.Standardabweichung));
        Layout.Zeile(e, "1,96-faches der Std.-Abw. (95 %) [mm]:", Layout.Mm(a.ZweiSigma95));

        // Score und Status hervorgehoben
        var box = sec.AddTable();
        box.Borders.Visible = false;
        box.AddColumn(Unit.FromCentimeter(10.5));
        box.AddColumn(Unit.FromCentimeter(breite - 10.5));
        box.TopPadding = Unit.FromPoint(5);
        box.BottomPadding = Unit.FromPoint(5);
        box.Shading.Color = Layout.Hintergrund;
        box.Format.SpaceBefore = Unit.FromPoint(6);

        var r1 = box.AddRow();
        r1.TopPadding = Unit.FromPoint(8);
        r1.Cells[0].AddParagraph($"Anteil der Maßabweichungen innerhalb der o. g. Grenzen (Score):");
        var score = r1.Cells[1].AddParagraph();
        var sf = score.AddFormattedText(Layout.Prozent(a.Score));
        sf.Bold = true;
        sf.Size = 14;
        var r2 = box.AddRow();
        r2.BottomPadding = Unit.FromPoint(8);
        r2.Cells[0].AddParagraph($"Kalibrierstatus (erforderlich: mindestens {Layout.Prozent(a.Parameter.Grenze, 0)}):");
        Layout.Status(r2.Cells[1].AddParagraph(), a, 14);
        foreach (var c in new[] { r1.Cells[0], r2.Cells[0] }) c.Format.LeftIndent = Unit.FromPoint(6);
        r1.VerticalAlignment = r2.VerticalAlignment = MigraDoc.DocumentObjectModel.Tables.VerticalAlignment.Center;

        // Unterschrift
        var abstand = sec.AddParagraph();
        abstand.Format.SpaceBefore = Unit.FromCentimeter(2.5);
        var u = sec.AddTable();
        u.Borders.Visible = false;
        u.AddColumn(Unit.FromCentimeter(6));
        u.AddColumn(Unit.FromCentimeter(breite - 12));
        u.AddColumn(Unit.FromCentimeter(6));
        var w = u.AddRow();
        w.Cells[0].AddParagraph(Layout.Datum(k.Erstellungsdatum));
        w.Cells[2].AddParagraph(Layout.Leer(k.Pruefer));
        var l = u.AddRow();
        foreach (int i in new[] { 0, 2 })
        {
            l.Cells[i].Borders.Top.Width = Unit.FromPoint(0.75);
            l.Cells[i].Borders.Top.Visible = true;
            l.Cells[i].Format.Font.Size = 8;
            l.Cells[i].Format.Font.Color = Layout.Grau;
        }
        l.Cells[0].AddParagraph("Datum");
        l.Cells[2].AddParagraph("Prüfer");

        return doc;
    }
}
