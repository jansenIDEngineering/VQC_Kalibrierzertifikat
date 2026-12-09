namespace Kalibrierzertifikat.Pdf;

/// <summary>Firmenlogo (eingebettete Ressource) als MigraDoc-Bildquelle.</summary>
internal static class Logo
{
    private static readonly Lazy<string> _base64 = new(() =>
    {
        using var s = typeof(Logo).Assembly.GetManifestResourceStream("Kalibrierzertifikat.Pdf.logo.png")
                      ?? throw new InvalidOperationException("Logo-Ressource fehlt.");
        using var ms = new MemoryStream();
        s.CopyTo(ms);
        return "base64:" + Convert.ToBase64String(ms.ToArray());
    });

    /// <summary>Bildquelle im MigraDoc-Format „base64:…“.</summary>
    public static string Base64 => _base64.Value;
}
