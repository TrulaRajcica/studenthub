using StudentHub.Web.Services.Profil;

namespace StudentHub.Tests;

/// <summary>Pravila profilne slike (TIM4-6/71): format, velicina i stvarni sadrzaj.</summary>
public class PraviloSlikeTesti
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0];

    private static PredlozenaSlika Slika(string naziv, long velicina, byte[] zaglavlje) =>
        new(naziv, velicina, zaglavlje);

    // --- format ---

    [Theory]
    [InlineData("profil.png")]
    [InlineData("profil.PNG")]
    [InlineData("profil.jpg")]
    [InlineData("profil.jpeg")]
    public void Format_PrihvacaPngIJpg(string naziv)
    {
        Assert.Null(new DopusteniFormatiSlike().Provjeri(Slika(naziv, 10, Png)));
    }

    [Theory]
    [InlineData("profil.gif")]
    [InlineData("skripta.exe")]
    [InlineData("bez-nastavka")]
    public void Format_OdbijaOstalo(string naziv)
    {
        Assert.NotNull(new DopusteniFormatiSlike().Provjeri(Slika(naziv, 10, Png)));
    }

    // --- velicina ---

    [Fact]
    public void Velicina_TocnoNaGraniciJeDopustena()
    {
        Assert.Null(new NajviseDvaMbSlike().Provjeri(Slika("a.png", NajviseDvaMbSlike.Granica, Png)));
    }

    [Fact]
    public void Velicina_BajtIznadGraniceJeOdbijen()
    {
        Assert.NotNull(new NajviseDvaMbSlike().Provjeri(Slika("a.png", NajviseDvaMbSlike.Granica + 1, Png)));
    }

    [Fact]
    public void Velicina_PrazanSadrzajJeOdbijen()
    {
        Assert.NotNull(new NajviseDvaMbSlike().Provjeri(Slika("a.png", 0, Png)));
    }

    // --- sadrzaj ---

    [Fact]
    public void Sadrzaj_PngSPngPotpisomJeDobar()
    {
        Assert.Null(new SadrzajOdgovaraSlici().Provjeri(Slika("a.png", 10, Png)));
    }

    [Fact]
    public void Sadrzaj_JpgSJpegPotpisomJeDobar()
    {
        Assert.Null(new SadrzajOdgovaraSlici().Provjeri(Slika("a.jpg", 10, Jpeg)));
    }

    [Fact]
    public void Sadrzaj_PngNazivSJpegSadrzajemJeOdbijen()
    {
        Assert.NotNull(new SadrzajOdgovaraSlici().Provjeri(Slika("a.png", 10, Jpeg)));
    }

    [Fact]
    public void Sadrzaj_TekstPodImenomSlikeJeOdbijen()
    {
        var tekst = "<script>alert(1)</script>"u8.ToArray();
        Assert.NotNull(new SadrzajOdgovaraSlici().Provjeri(Slika("a.png", tekst.Length, tekst)));
    }

    [Fact]
    public void Sadrzaj_PrazanZaglavljeJeOdbijen()
    {
        Assert.NotNull(new SadrzajOdgovaraSlici().Provjeri(Slika("a.jpg", 0, [])));
    }

    [Fact]
    public void Sadrzaj_NepoznatNastavakNijeBrigaOvogPravila()
    {
        // takav naziv odbija DopusteniFormatiSlike; svako pravilo radi samo svoj posao
        Assert.Null(new SadrzajOdgovaraSlici().Provjeri(Slika("a.gif", 10, Png)));
    }
}
