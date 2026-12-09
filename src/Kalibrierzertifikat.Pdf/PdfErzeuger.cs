using Kalibrierzertifikat.Core;
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;

namespace Kalibrierzertifikat.Pdf;

/// <summary>Erzeugt Zertifikat und Detailbericht als PDF-Dateien.</summary>
public static class PdfErzeuger
{
    /// <summary>
    /// Schreibt <c>&lt;Seriennummer&gt;_Prüfzertifikat.pdf</c> und <c>…_Detail.pdf</c> in <paramref name="ordner"/>
    /// (wird bei Bedarf angelegt). Vorhandene Dateien werden nicht überschrieben, sondern es wird hochgezählt.
    /// </summary>
    public static Ausgabedateien Erzeugen(Auswertung auswertung, Kopfdaten kopfdaten, string ordner)
    {
        Directory.CreateDirectory(ordner);
        var dateien = Dateinamen.FreieNamen(ordner, kopfdaten.Seriennummer);
        ZertifikatSpeichern(auswertung, kopfdaten, dateien.Zertifikat);
        DetailSpeichern(auswertung, kopfdaten, dateien.Detail);
        return dateien;
    }

    public static void ZertifikatSpeichern(Auswertung auswertung, Kopfdaten kopfdaten, string pfad) =>
        Speichern(ZertifikatPdf.Erstellen(auswertung, kopfdaten), pfad);

    public static void DetailSpeichern(Auswertung auswertung, Kopfdaten kopfdaten, string pfad)
    {
        var diagramm = Path.Combine(Path.GetTempPath(), $"vqc_diagramm_{Guid.NewGuid():N}.pdf");
        try
        {
            double b = DetailPdf.DiagrammBreiteCm, h = DetailPdf.DiagrammHoeheCm;
            int ausserhalb = Streudiagramm.AlsPdfSpeichern(auswertung, diagramm,
                b / 2.54 * 72, h / 2.54 * 72);
            Speichern(DetailPdf.Erstellen(auswertung, kopfdaten, diagramm, b, ausserhalb), pfad);
        }
        finally
        {
            try { File.Delete(diagramm); } catch (IOException) { /* temporäre Datei, nicht kritisch */ }
        }
    }

    private static void Speichern(Document doc, string pfad)
    {
        var renderer = new PdfDocumentRenderer { Document = doc };
        renderer.RenderDocument();
        // Erst in eine temporäre Datei schreiben, damit bei einem Fehler keine halbe PDF zurückbleibt.
        var temp = pfad + ".tmp";
        renderer.PdfDocument.Save(temp);
        File.Move(temp, pfad, overwrite: false);
    }
}
