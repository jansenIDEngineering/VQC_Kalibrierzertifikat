namespace Kalibrierzertifikat.Core.Tests;

public class LochrasterTests
{
    private readonly Lochraster _raster = Lochraster.Standard;

    [Fact]
    public void Standardblech_hat_499500_Paare()
    {
        Assert.Equal(499_500, _raster.AnzahlPaare);
        Assert.Equal(50, _raster.Nennmasse[0], 12);
        Assert.Equal(50 * Math.Sqrt(39 * 39 + 24 * 24), _raster.Nennmasse[^1], 9);
    }

    [Theory]
    [InlineData(250.008305, 250.0)]
    [InlineData(249.99, 250.0)]
    [InlineData(70.70, 70.710678118654755)]          // 1/1 diagonal
    [InlineData(1650.98, 1650.7574019219178)]         // 50·√1090, größte Abweichung in „Müller 01 mit Stengel“
    [InlineData(2289.838138, 2289.6506283710299)]     // ganze Diagonale 39/24
    public void Ordnet_Sollwert_dem_naechsten_Nennmass_zu(double soll, double nennmass)
    {
        var (n, unsicherheit) = _raster.Zuordnen(soll);
        Assert.Equal(nennmass, n, 9);
        Assert.True(unsicherheit < Lochraster.UnsicherAb, $"Unsicherheit {unsicherheit}");
    }

    [Fact]
    public void Wert_in_der_Mitte_zwischen_zwei_Nennmassen_ist_unsicher()
    {
        // Nennmaße 250 (√25) und 254,95 (√26): Mitte ≈ 252,475
        double mitte = (250 + 50 * Math.Sqrt(26)) / 2;
        var (_, unsicherheit) = _raster.Zuordnen(mitte - 0.01);
        Assert.True(unsicherheit >= Lochraster.UnsicherAb);
    }
}
