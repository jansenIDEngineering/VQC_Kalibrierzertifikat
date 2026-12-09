using System.Buffers.Binary;
using System.IO.Compression;

namespace Kalibrierzertifikat.Pdf;

/// <summary>Minimaler PNG-Encoder (RGB, 8 Bit) ohne externe Abhängigkeiten.</summary>
internal static class PngSchreiber
{
    private static readonly uint[] CrcTabelle = Enumerable.Range(0, 256).Select(n =>
    {
        uint c = (uint)n;
        for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
        return c;
    }).ToArray();

    /// <param name="rgb">Pixel zeilenweise, je 3 Byte (R, G, B).</param>
    public static byte[] Schreiben(int breite, int hoehe, byte[] rgb)
    {
        if (rgb.Length != breite * hoehe * 3) throw new ArgumentException("Pixelanzahl passt nicht.");

        using var ms = new MemoryStream();
        ms.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);

        var ihdr = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(0), breite);
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4), hoehe);
        ihdr[8] = 8;  // Bit-Tiefe
        ihdr[9] = 2;  // Farbtyp RGB
        Chunk(ms, "IHDR", ihdr);

        using (var roh = new MemoryStream())
        {
            using (var z = new ZLibStream(roh, CompressionLevel.Optimal, leaveOpen: true))
            {
                int zeile = breite * 3;
                for (int y = 0; y < hoehe; y++)
                {
                    z.WriteByte(0); // Filter: keiner
                    z.Write(rgb, y * zeile, zeile);
                }
            }
            Chunk(ms, "IDAT", roh.ToArray());
        }
        Chunk(ms, "IEND", []);
        return ms.ToArray();
    }

    private static void Chunk(Stream s, string typ, byte[] daten)
    {
        Span<byte> b4 = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(b4, daten.Length);
        s.Write(b4);
        var typBytes = System.Text.Encoding.ASCII.GetBytes(typ);
        s.Write(typBytes);
        s.Write(daten);
        uint crc = 0xFFFFFFFFu;
        foreach (var b in typBytes) crc = CrcTabelle[(crc ^ b) & 0xFF] ^ (crc >> 8);
        foreach (var b in daten) crc = CrcTabelle[(crc ^ b) & 0xFF] ^ (crc >> 8);
        BinaryPrimitives.WriteUInt32BigEndian(b4, crc ^ 0xFFFFFFFFu);
        s.Write(b4);
    }
}
