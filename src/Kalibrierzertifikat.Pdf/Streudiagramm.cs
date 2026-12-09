using Kalibrierzertifikat.Core;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace Kalibrierzertifikat.Pdf;

/// <summary>
/// Streudiagramm „Abweichung über Sollwert“ mit Toleranzgrenzen und Mittelwert je Nennmaßbereich.
/// Achsen und Linien sind Vektorgrafik; die ca. 500 000 Messpunkte werden als Rasterbild eingebettet,
/// damit die PDF-Datei klein bleibt.
/// </summary>
internal static class Streudiagramm
{
    private const double RandLinks = 58, RandRechts = 12, RandOben = 30, RandUnten = 40;
    private const double PixelProPunkt = 3;

    private static readonly XColor FarbeOk = XColor.FromArgb(0x1F, 0x6F, 0xC5);
    private static readonly XColor FarbeNichtOk = XColor.FromArgb(0xD9, 0x3A, 0x2B);
    private static readonly XColor FarbeToleranz = XColor.FromArgb(0x1E, 0x7B, 0x34);
    private static readonly XColor FarbeMittel = XColor.FromArgb(0x11, 0x11, 0x11);
    private static readonly XColor FarbeAchse = XColor.FromArgb(0x44, 0x44, 0x44);
    private static readonly XColor FarbeRaster = XColor.FromArgb(0xDD, 0xDD, 0xDD);

    /// <summary>Zeichnet das Diagramm als einseitige PDF-Datei (wird in MigraDoc als Bild eingebunden).</summary>
    /// <returns>Anzahl der Werte, die außerhalb des Darstellungsbereichs liegen und am Rand gezeichnet wurden.</returns>
    public static int AlsPdfSpeichern(Auswertung a, string pfad, double breitePt, double hoehePt)
    {
        Layout.Initialisieren();
        using var pdf = new PdfDocument();
        var seite = pdf.AddPage();
        seite.Width = XUnit.FromPoint(breitePt);
        seite.Height = XUnit.FromPoint(hoehePt);
        int ausserhalb;
        using (var gfx = XGraphics.FromPdfPage(seite))
            ausserhalb = Zeichnen(gfx, a, new XRect(0, 0, breitePt, hoehePt));
        pdf.Save(pfad);
        return ausserhalb;
    }

    private static int Zeichnen(XGraphics gfx, Auswertung a, XRect gesamt)
    {
        var werte = a.Messdatei.Messwerte;
        var p = a.Parameter;

        // ---- Wertebereiche ----
        double xMax = SchoeneGrenze(a.Gesamt.MaxSollwert, 250);
        double tolMax = Math.Max(Math.Abs(p.ZulaessigeAbweichung(0)), Math.Abs(p.ZulaessigeAbweichung(xMax)));
        double q999 = Quantil(werte.Select(w => Math.Abs(w.Abweichung)).ToArray(), 0.999);
        double ySchritt = SchoenerSchritt(Math.Max(tolMax * 1.25, q999 * 1.1) * 2 / 8);
        double yMax = Math.Ceiling(Math.Max(tolMax * 1.25, q999 * 1.1) / ySchritt) * ySchritt;
        double xSchritt = SchoenerSchritt(xMax / 10);

        var plot = new XRect(gesamt.X + RandLinks, gesamt.Y + RandOben,
            gesamt.Width - RandLinks - RandRechts, gesamt.Height - RandOben - RandUnten);
        double X(double soll) => plot.Left + soll / xMax * plot.Width;
        double Y(double abw) => plot.Top + (yMax - abw) / (2 * yMax) * plot.Height;

        var schrift = new XFont(Layout.Schrift, 7.5);
        var schriftFett = new XFont(Layout.Schrift, 8, XFontStyleEx.Bold);
        var achsenPen = new XPen(FarbeAchse, 0.6);
        var rasterPen = new XPen(FarbeRaster, 0.4);

        // ---- Raster und Beschriftung ----
        for (double x = 0; x <= xMax + 1e-9; x += xSchritt)
        {
            gfx.DrawLine(rasterPen, X(x), plot.Top, X(x), plot.Bottom);
            gfx.DrawString(x.ToString("0", Layout.De), schrift, XBrushes.Black,
                new XRect(X(x) - 30, plot.Bottom + 3, 60, 10), XStringFormats.TopCenter);
        }
        for (double y = -yMax; y <= yMax + 1e-12; y += ySchritt)
        {
            gfx.DrawLine(rasterPen, plot.Left, Y(y), plot.Right, Y(y));
            double wert = Math.Abs(y) < ySchritt / 1000 ? 0 : y; // keine „-0,000“
            gfx.DrawString(wert.ToString("0.000", Layout.De), schrift, XBrushes.Black,
                new XRect(plot.Left - 52, Y(y) - 5, 48, 10), XStringFormats.CenterRight);
        }

        // ---- Punktwolke als Rasterbild ----
        int bw = (int)Math.Round(plot.Width * PixelProPunkt), bh = (int)Math.Round(plot.Height * PixelProPunkt);
        var anzahlOk = new int[bw * bh];
        var anzahlNok = new int[bw * bh];
        int ausserhalb = 0;
        for (int k = 0; k < werte.Count; k++)
        {
            var w = werte[k];
            double abw = w.Abweichung;
            if (Math.Abs(abw) > yMax) { ausserhalb++; abw = Math.Sign(abw) * yMax; }
            int px = Math.Clamp((int)(w.Sollwert / xMax * bw), 0, bw - 1);
            int py = Math.Clamp((int)((yMax - abw) / (2 * yMax) * bh), 0, bh - 1);
            if (a.Ok[k]) anzahlOk[py * bw + px]++; else anzahlNok[py * bw + px]++;
        }
        var bild = Einfaerben(bw, bh, anzahlOk, anzahlNok);
        using (var ms = new MemoryStream(PngSchreiber.Schreiben(bw, bh, bild)))
        {
            using var ximg = XImage.FromStream(ms);
            gfx.DrawImage(ximg, plot);
        }

        // Raster über dem Bild nochmals dünn andeuten, damit es lesbar bleibt
        var rasterOben = new XPen(XColor.FromArgb(60, 0x99, 0x99, 0x99), 0.3);
        for (double x = xSchritt; x < xMax - 1e-9; x += xSchritt) gfx.DrawLine(rasterOben, X(x), plot.Top, X(x), plot.Bottom);
        for (double y = -yMax + ySchritt; y < yMax - 1e-12; y += ySchritt) gfx.DrawLine(rasterOben, plot.Left, Y(y), plot.Right, Y(y));

        // ---- Nulllinie, Toleranzgrenzen, Mittelwerte ----
        gfx.DrawLine(new XPen(FarbeAchse, 0.6), plot.Left, Y(0), plot.Right, Y(0));
        var tolPen = new XPen(FarbeToleranz, 1.4) { DashStyle = XDashStyle.Dash };
        gfx.DrawLine(tolPen, X(0), Y(p.ZulaessigeAbweichung(0)), X(xMax), Y(p.ZulaessigeAbweichung(xMax)));
        gfx.DrawLine(tolPen, X(0), Y(-p.ZulaessigeAbweichung(0)), X(xMax), Y(-p.ZulaessigeAbweichung(xMax)));

        var mittelPunkte = a.Bereiche
            .Select(b => new XPoint(X((b.VonMm + b.BisMm) / 2), Y(Math.Clamp(b.Kennzahlen.Mittelwert, -yMax, yMax))))
            .ToArray();
        if (mittelPunkte.Length > 1) gfx.DrawLines(new XPen(FarbeMittel, 1.2), mittelPunkte);
        foreach (var pt in mittelPunkte) gfx.DrawEllipse(new XSolidBrush(FarbeMittel), pt.X - 2, pt.Y - 2, 4, 4);

        gfx.DrawRectangle(achsenPen, plot);

        // ---- Achsentitel ----
        gfx.DrawString("Sollwert L [mm]", schriftFett, XBrushes.Black,
            new XRect(plot.Left, plot.Bottom + 16, plot.Width, 12), XStringFormats.TopCenter);
        var zustand = gfx.Save();
        gfx.RotateAtTransform(-90, new XPoint(gesamt.X + 9, plot.Top + plot.Height / 2));
        gfx.DrawString("Abweichung Ist − Soll [mm]", schriftFett, XBrushes.Black,
            new XPoint(gesamt.X + 9, plot.Top + plot.Height / 2), XStringFormats.Center);
        gfx.Restore(zustand);

        // ---- Legende ----
        double lx = plot.Left, ly = gesamt.Y + 10;
        lx = Legende(gfx, schrift, lx, ly, b => b.DrawRectangle(new XSolidBrush(FarbeOk), lx, ly - 3, 7, 7), "innerhalb der Toleranz");
        lx = Legende(gfx, schrift, lx, ly, b => b.DrawRectangle(new XSolidBrush(FarbeNichtOk), lx, ly - 3, 7, 7), "außerhalb der Toleranz");
        lx = Legende(gfx, schrift, lx, ly, b => b.DrawLine(tolPen, lx - 2, ly + 0.5, lx + 12, ly + 0.5),
            $"zulässige Abweichung ± ({Layout.Zahl(p.KonstanteVqc)} + L/{Layout.Zahl(p.LaengenfaktorVqc)} − {Layout.Zahl(p.KonstanteKmm)} − L/{Layout.Zahl(p.LaengenfaktorKmm)}) µm", 16);
        Legende(gfx, schrift, lx, ly, b =>
        {
            b.DrawLine(new XPen(FarbeMittel, 1.2), lx - 2, ly + 0.5, lx + 12, ly + 0.5);
            b.DrawEllipse(new XSolidBrush(FarbeMittel), lx + 3, ly - 1.5, 4, 4);
        }, "Mittelwert je Nennmaßbereich", 16);

        return ausserhalb;
    }

    private static double Legende(XGraphics gfx, XFont schrift, double x, double y, Action<XGraphics> symbol, string text, double symbolBreite = 10)
    {
        symbol(gfx);
        double tx = x + symbolBreite + 2;
        gfx.DrawString(text, schrift, XBrushes.Black, new XPoint(tx, y + 3.5));
        return tx + gfx.MeasureString(text, schrift).Width + 16;
    }

    private static byte[] Einfaerben(int bw, int bh, int[] ok, int[] nok)
    {
        int max = 1;
        for (int i = 0; i < ok.Length; i++) max = Math.Max(max, ok[i] + nok[i]);
        double logMax = Math.Log(1 + max);

        var rgb = new byte[bw * bh * 3];
        for (int i = 0; i < ok.Length; i++)
        {
            int n = ok[i] + nok[i];
            byte r = 255, g = 255, b = 255;
            if (n > 0)
            {
                var farbe = nok[i] > 0 ? FarbeNichtOk : FarbeOk;
                double t = 0.45 + 0.55 * Math.Log(1 + n) / logMax;
                r = Mischen(farbe.R, t); g = Mischen(farbe.G, t); b = Mischen(farbe.B, t);
            }
            rgb[i * 3] = r; rgb[i * 3 + 1] = g; rgb[i * 3 + 2] = b;
        }
        return rgb;

        static byte Mischen(byte ziel, double t) => (byte)Math.Round(255 + (ziel - 255) * t);
    }

    private static double Quantil(double[] werte, double q)
    {
        if (werte.Length == 0) return 0;
        Array.Sort(werte);
        return werte[Math.Clamp((int)Math.Ceiling(q * werte.Length) - 1, 0, werte.Length - 1)];
    }

    private static double SchoeneGrenze(double wert, double schritt) =>
        Math.Max(schritt, Math.Ceiling(wert / schritt) * schritt);

    /// <summary>Rundet auf 1, 2, 2,5 oder 5 × 10^n.</summary>
    private static double SchoenerSchritt(double roh)
    {
        if (!(roh > 0)) return 1;
        double basis = Math.Pow(10, Math.Floor(Math.Log10(roh)));
        double m = roh / basis;
        double f = m <= 1 ? 1 : m <= 2 ? 2 : m <= 2.5 ? 2.5 : m <= 5 ? 5 : 10;
        return f * basis;
    }
}
