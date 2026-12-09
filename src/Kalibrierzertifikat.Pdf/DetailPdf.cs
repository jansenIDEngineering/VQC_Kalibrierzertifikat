using Kalibrierzertifikat.Core;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;

namespace Kalibrierzertifikat.Pdf;

/// <summary>Detailbericht: Kopfdaten, Parameter, Gesamtergebnis, Tabelle nach Nennmaßbereichen, Hinweise und Streudiagramm.</summary>
internal static class DetailPdf
{
    /// <param name="diagrammPfad">Einseitige PDF mit dem Streudiagramm (siehe <see cref="Streudiagramm"/>).</param>
    public static Document Erstellen(Auswertung a, Kopfdaten k, string diagrammPfad, double diagrammBreiteCm,
        int ausserhalbDargestellt)
    {
        var doc = Layout.NeuesDokument("VQC-Kalibrierzertifikat – Detailbericht", $"Seriennummer {k.Seriennummer}");
        string fuss = $"VQC-Kalibrierzertifikat – Detailbericht · Seriennummer {Layout.Leer(k.Seriennummer)}";

        // ================= Seite 1: Daten und Ergebnis =================
        var sec = Layout.NeueSeite(doc);
        Layout.Fusszeile(sec, fuss);
        Layout.Kopf(sec, "Detailbericht", "zum VQC-Kalibrierzertifikat");
        double breite = Layout.Nutzbreite(sec);

        var datei = a.Messdatei;
        var t = Layout.Wertetabelle(sec, 4.4, breite - 4.4);
        Layout.Zeile(t, "Maschinentyp:", Layout.Leer(k.Maschinentyp));
        Layout.Zeile(t, "Artikelnummer:", Layout.Leer(k.Artikelnummer));
        Layout.Zeile(t, "Seriennummer:", Layout.Leer(k.Seriennummer), fett: true);
        Layout.Zeile(t, "Kalibrierblech-Nr.:", Layout.Leer(k.Kalibrierblechnummer));
        Layout.Zeile(t, "Hinweise:", string.Join("\n", new[] { k.Hinweis1, k.Hinweis2 }.Where(h => !string.IsNullOrWhiteSpace(h))));
        Layout.Zeile(t, "Prüfdatum:", $"{Layout.Datum(datei.Pruefdatum)}, {datei.Uhrzeit:HH\\:mm} Uhr");
        Layout.Zeile(t, "Zeichnung:", datei.Zeichnung);
        Layout.Zeile(t, "Quelldatei:", Path.GetFileName(datei.Dateipfad));
        Layout.Zeile(t, "Prüfer / erstellt am:", $"{Layout.Leer(k.Pruefer)} / {Layout.Datum(k.Erstellungsdatum)}");

        sec.AddParagraph("Bewertungsgrundlage", StyleNames.Heading2);
        sec.AddParagraph(Layout.ErlaubteAbweichungText(a.Parameter));
        var par = Layout.Wertetabelle(sec, 8.5, breite - 8.5);
        par.Format.Font.Size = 9;
        Layout.Zeile(par, "Zul. Abweichung bei L = 50 mm / 1000 mm / 2000 mm:",
            $"± {Layout.Mm(a.Parameter.ZulaessigeAbweichung(50))} / {Layout.Mm(a.Parameter.ZulaessigeAbweichung(1000))} / {Layout.Mm(a.Parameter.ZulaessigeAbweichung(2000))} mm");
        Layout.Zeile(par, "Erforderlicher Anteil innerhalb der Toleranz:", Layout.Prozent(a.Parameter.Grenze, 0));

        sec.AddParagraph("Gesamtergebnis", StyleNames.Heading2);
        var e = Layout.Wertetabelle(sec, 8.5, breite - 8.5);
        Layout.Zeile(e, "Anzahl der betrachteten Maße:", Layout.Ganzzahl(a.Gesamt.Anzahl));
        Layout.Zeile(e, "davon innerhalb der Toleranz:", Layout.Ganzzahl(a.Gesamt.AnzahlOk));
        Layout.Zeile(e, "Score (Anteil innerhalb der Toleranz):", Layout.Prozent(a.Score), fett: true);
        Layout.Zeile(e, "Mittelwert der Abweichung [mm]:", Layout.Mm(a.Gesamt.Mittelwert));
        Layout.Zeile(e, "Standardabweichung [mm]:", Layout.Mm(a.Gesamt.Standardabweichung));
        Layout.Zeile(e, "1,96-faches der Std.-Abw. (95 %) [mm]:", Layout.Mm(a.ZweiSigma95));
        Layout.Zeile(e, "Sollwerte von … bis [mm]:", $"{Layout.Mm(a.Gesamt.MinSollwert, 2)} … {Layout.Mm(a.Gesamt.MaxSollwert, 2)}");
        var s = e.AddRow();
        s.Cells[0].AddParagraph("Kalibrierstatus:");
        Layout.Status(s.Cells[1].AddParagraph(), a, 11);

        // ================= Tabelle nach Nennmaßbereichen =================
        sec.AddParagraph("Ergebnis nach Nennmaßbereichen", StyleNames.Heading2);
        var hinweis = sec.AddParagraph(
            "Jeder Sollwert wird dem nächstgelegenen Nennmaß auf dem idealen Lochraster zugeordnet " +
            "(50 mm · √(i² + j²)). „bis 250“ umfasst Nennmaße über 125 mm bis einschließlich 250 mm.");
        hinweis.Format.Font.Size = 8;
        hinweis.Format.Font.Color = Layout.Grau;
        hinweis.Format.SpaceAfter = Unit.FromPoint(4);
        hinweis.Format.KeepWithNext = true;
        BereichsTabelle(sec, a);

        // ================= Hinweise =================
        var hinweise = Hinweise(a, ausserhalbDargestellt).ToList();
        if (hinweise.Count > 0)
        {
            sec.AddParagraph("Hinweise zur Auswertung", StyleNames.Heading2);
            foreach (var h in hinweise)
            {
                var p = sec.AddParagraph("• " + h);
                p.Format.LeftIndent = Unit.FromCentimeter(0.4);
                p.Format.FirstLineIndent = Unit.FromCentimeter(-0.4);
                p.Format.Font.Size = 9;
            }
        }

        // ================= Diagramm (Querformat) =================
        var dsec = Layout.NeueSeite(doc, Orientation.Landscape);
        Layout.Fusszeile(dsec, fuss);
        dsec.AddParagraph("Abweichung über Sollwert", StyleNames.Heading2).Format.SpaceBefore = 0;
        var bild = dsec.AddImage(diagrammPfad);
        bild.Width = Unit.FromCentimeter(diagrammBreiteCm);
        bild.LockAspectRatio = true;
        var unter = dsec.AddParagraph(
            $"Jeder Punkt ist ein gemessener Lochmittelpunktabstand ({Layout.Ganzzahl(a.Gesamt.Anzahl)} Werte). " +
            "Dichtere Bereiche sind kräftiger dargestellt. Rote Punkte liegen außerhalb der zulässigen Abweichung.");
        unter.Format.Font.Size = 8;
        unter.Format.Font.Color = Layout.Grau;

        return doc;
    }

    /// <summary>Breite des Diagramms (Querformat-Nutzbreite) in cm.</summary>
    public const double DiagrammBreiteCm = 29.7 - 2 - 1.8;
    public const double DiagrammHoeheCm = 15.2;

    private static void BereichsTabelle(Section sec, Auswertung a)
    {
        var t = sec.AddTable();
        t.Borders.Width = Unit.FromPoint(0.4);
        t.Borders.Color = new Color(0xC8, 0xD0, 0xDC);
        t.Format.Font.Size = 8.5;
        t.TopPadding = Unit.FromPoint(1.5);
        t.BottomPadding = Unit.FromPoint(1.5);
        double[] spalten = [2.2, 1.9, 1.9, 2.0, 2.4, 2.4, 4.1];
        foreach (var b in spalten)
        {
            var c = t.AddColumn(Unit.FromCentimeter(b));
            c.Format.Alignment = ParagraphAlignment.Right;
        }
        t.Columns[0].Format.Alignment = ParagraphAlignment.Left;

        var kopf = t.AddRow();
        kopf.HeadingFormat = true;
        kopf.Shading.Color = Layout.Dunkelblau;
        kopf.Format.Font.Color = Colors.White;
        kopf.Format.Font.Bold = true;
        kopf.VerticalAlignment = VerticalAlignment.Center;
        string[] titel = ["Nennmaß-\nbereich [mm]", "Anzahl", "innerhalb\nToleranz", "Anteil\ninnerhalb", "Mittelwert\nAbw. [mm]", "Std.-Abw.\n[mm]", "Sollwerte\nvon … bis [mm]"];
        for (int i = 0; i < titel.Length; i++) kopf.Cells[i].AddParagraph(titel[i]);

        bool gerade = false;
        foreach (var b in a.Bereiche)
        {
            var r = t.AddRow();
            if (gerade) r.Shading.Color = Layout.Hintergrund;
            gerade = !gerade;
            var kz = b.Kennzahlen;
            r.Cells[0].AddParagraph(b.Bezeichnung);
            r.Cells[1].AddParagraph(Layout.Ganzzahl(kz.Anzahl));
            r.Cells[2].AddParagraph(Layout.Ganzzahl(kz.AnzahlOk));
            var anteil = r.Cells[3].AddParagraph(Layout.Prozent(kz.AnteilOk, 1));
            anteil.Format.Font.Color = kz.AnteilOk >= a.Parameter.Grenze ? Layout.Gruen : Layout.Rot;
            anteil.Format.Font.Bold = true;
            r.Cells[4].AddParagraph(Layout.Mm(kz.Mittelwert));
            r.Cells[5].AddParagraph(Layout.Mm(kz.Standardabweichung));
            r.Cells[6].AddParagraph($"{Layout.Mm(kz.MinSollwert, 2)} … {Layout.Mm(kz.MaxSollwert, 2)}");
        }

        var g = t.AddRow();
        g.Format.Font.Bold = true;
        g.Borders.Top.Width = Unit.FromPoint(1);
        var gz = a.Gesamt;
        g.Cells[0].AddParagraph("Gesamt");
        g.Cells[1].AddParagraph(Layout.Ganzzahl(gz.Anzahl));
        g.Cells[2].AddParagraph(Layout.Ganzzahl(gz.AnzahlOk));
        var ga = g.Cells[3].AddParagraph(Layout.Prozent(gz.AnteilOk, 1));
        ga.Format.Font.Color = a.Erfolgreich ? Layout.Gruen : Layout.Rot;
        g.Cells[4].AddParagraph(Layout.Mm(gz.Mittelwert));
        g.Cells[5].AddParagraph(Layout.Mm(gz.Standardabweichung));
        g.Cells[6].AddParagraph($"{Layout.Mm(gz.MinSollwert, 2)} … {Layout.Mm(gz.MaxSollwert, 2)}");

        // Tabelle nicht über einen Seitenumbruch zerreißen (passt bei ~20 Bereichen auf eine Seite).
        if (t.Rows.Count <= 30) t.Rows[0].KeepWith = t.Rows.Count - 1;
    }

    private static IEnumerable<string> Hinweise(Auswertung a, int ausserhalb)
    {
        var d = a.Messdatei;
        int erwartet = Lochraster.Standard.AnzahlPaare;
        if (a.Gesamt.Anzahl != erwartet)
            yield return $"Die Datei enthält {Layout.Ganzzahl(a.Gesamt.Anzahl)} Messwerte; bei einem vollständigen Lochrasterblech " +
                         $"40 × 25 wären es {Layout.Ganzzahl(erwartet)}.";
        foreach (var h in d.Hinweise) yield return h;
        if (d.Fehler.Count > 0)
            yield return $"{d.Fehler.Count} Zeile(n) der Quelldatei konnten nicht gelesen werden und sind nicht berücksichtigt, z. B. " +
                         string.Join("; ", d.Fehler.Take(3).Select(f => $"Zeile {f.Zeile}: {f.Grund}")) + ".";
        if (a.AnzahlUnsicher > 0)
            yield return $"{Layout.Ganzzahl(a.AnzahlUnsicher)} Sollwert(e) ließen sich keinem Nennmaß eindeutig zuordnen " +
                         $"(z. B. {Layout.Mm(a.UnsichereBeispiele[0].Sollwert, 3)} mm). Das kann auf ein anderes Kalibrierblech oder " +
                         "eine fehlerhafte Messung hinweisen. Die Bereichstabelle ist dann nur eingeschränkt aussagekräftig; " +
                         "Score und Status sind davon nicht betroffen.";
        if (ausserhalb > 0)
            yield return $"{Layout.Ganzzahl(ausserhalb)} Wert(e) liegen außerhalb des Darstellungsbereichs des Diagramms und sind am Rand eingezeichnet.";
    }
}
