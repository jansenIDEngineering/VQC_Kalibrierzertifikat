namespace Kalibrierzertifikat.Core;

/// <summary>
/// Parameter der Toleranzberechnung nach VDI/VDE 2617: E = A + L/K in µm (L in mm).
/// Zulässig ist die Längenmessabweichung der VQC abzüglich der Unsicherheit der Sollmaße (Koordinatenmessmaschine).
/// </summary>
/// <param name="KonstanteVqc">A der VQC in µm (Standard 30).</param>
/// <param name="LaengenfaktorVqc">K der VQC (Standard 50).</param>
/// <param name="KonstanteKmm">A der Koordinatenmessmaschine in µm (Standard 2,2).</param>
/// <param name="LaengenfaktorKmm">K der Koordinatenmessmaschine (Standard 300).</param>
/// <param name="Grenze">Mindestanteil der Werte innerhalb der Toleranz (Standard 0,95).</param>
public sealed record Toleranzparameter(
    double KonstanteVqc,
    double LaengenfaktorVqc,
    double KonstanteKmm,
    double LaengenfaktorKmm,
    double Grenze)
{
    public static Toleranzparameter Standard { get; } = new(30, 50, 2.2, 300, 0.95);

    /// <summary>
    /// Zulässige Abweichung (±) in mm für den Sollwert <paramref name="laengeMm"/>.
    /// Entspricht der Excel-Formel <c>($U$2+D/$V$2-$U$3-D/$V$3)/1000</c>.
    /// </summary>
    public double ZulaessigeAbweichung(double laengeMm) =>
        (KonstanteVqc + laengeMm / LaengenfaktorVqc - KonstanteKmm - laengeMm / LaengenfaktorKmm) / 1000;

    /// <summary>Wirft eine Ausnahme, wenn die Parameter nicht sinnvoll sind.</summary>
    public void Pruefen()
    {
        if (!(LaengenfaktorVqc > 0) || !(LaengenfaktorKmm > 0))
            throw new ArgumentException("Die Längenfaktoren müssen größer als 0 sein.");
        if (!double.IsFinite(KonstanteVqc) || !double.IsFinite(KonstanteKmm))
            throw new ArgumentException("Die Konstanten müssen Zahlen sein.");
        if (!(Grenze > 0 && Grenze <= 1))
            throw new ArgumentException("Die Grenze muss zwischen 0 % und 100 % liegen.");
    }
}
