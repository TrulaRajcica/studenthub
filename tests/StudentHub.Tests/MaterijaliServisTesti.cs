using Microsoft.EntityFrameworkCore;
using Moq;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Pohrana;
using StudentHub.Web.Services.Projekti.Materijali;

namespace StudentHub.Tests;

/// <summary>
/// Jedinicni testovi MaterijaliServisa (TIM4-61, TIM4-205).
///
/// Pohrana i pravila su <b>mockovi</b> (Moq): disk se ne dira, a provjerava se i sto je
/// servis pozvao, ne samo sto je vratio. Zamjenu datoteke pokriva
/// <see cref="ZamjenaMaterijalaTesti"/>, ovdje su dodavanje, poveznice i brisanje.
/// </summary>
public class MaterijaliServisTesti
{
    /// <summary>Mock pohrane koji na svako spremanje vraca zadani URL.</summary>
    private static Mock<IPohranaDatoteka> Pohrana(string url = "/materijali/abc.png", string naziv = "slika.png")
    {
        var mock = new Mock<IPohranaDatoteka>();
        mock.Setup(p => p.SpremiAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(new SpremljenaDatoteka(url, naziv, 1024));
        mock.Setup(p => p.ObrisiAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
        return mock;
    }

    private static Mock<IPraviloDatoteke> PraviloKojeProde()
    {
        var mock = new Mock<IPraviloDatoteke>();
        mock.Setup(p => p.Provjeri(It.IsAny<PredlozenaDatoteka>())).Returns((string?)null);
        return mock;
    }

    private static Mock<IPraviloDatoteke> PraviloKojePada(string poruka)
    {
        var mock = new Mock<IPraviloDatoteke>();
        mock.Setup(p => p.Provjeri(It.IsAny<PredlozenaDatoteka>())).Returns(poruka);
        return mock;
    }

    private static MaterijaliServis Servis(TestBaza baza, IPohranaDatoteka pohrana,
                                           params IPraviloDatoteke[] pravila) =>
        new(baza.Db, pohrana, pravila);

    private static MemoryStream Sadrzaj() => new(new byte[] { 1, 2, 3, 4 });

    // ---------- dohvat ----------

    [Fact]
    public async Task DohvatiZaVlasnikaAsync_vraca_projekt_vlasniku()
    {
        using var baza = new TestBaza();
        var servis = Servis(baza, Pohrana().Object);

        var projekt = await servis.DohvatiZaVlasnikaAsync(baza.Projekt.Id, baza.Ana.Id);

        Assert.NotNull(projekt);
    }

    [Fact]
    public async Task DohvatiZaVlasnikaAsync_tudem_korisniku_vraca_null()
    {
        using var baza = new TestBaza();
        var servis = Servis(baza, Pohrana().Object);

        Assert.Null(await servis.DohvatiZaVlasnikaAsync(baza.Projekt.Id, baza.Ivan.Id));
    }

    [Fact]
    public async Task DohvatiZaVlasnikaAsync_za_obrisan_projekt_vraca_null()
    {
        using var baza = new TestBaza();
        var servis = Servis(baza, Pohrana().Object);

        Assert.Null(await servis.DohvatiZaVlasnikaAsync(baza.Obrisan.Id, baza.Ana.Id));
    }

    // ---------- dodavanje datoteke ----------

    [Fact]
    public async Task DodajDatotekuAsync_sprema_datoteku_i_upisuje_materijal()
    {
        using var baza = new TestBaza();
        var pohrana = Pohrana();
        var servis = Servis(baza, pohrana.Object, PraviloKojeProde().Object);

        var rezultat = await servis.DodajDatotekuAsync(
            baza.Projekt.Id, baza.Ana.Id, Sadrzaj(), "slika.png", 1024);

        Assert.True(rezultat.Uspjeh);
        pohrana.Verify(p => p.SpremiAsync(It.IsAny<Stream>(), "slika.png", "materijali"), Times.Once);

        var materijal = await baza.Db.Materijali.SingleAsync(m => m.ProjektId == baza.Projekt.Id);
        Assert.Equal("/materijali/abc.png", materijal.Url);
        Assert.Equal(TipMaterijala.Slika, materijal.Tip);
    }

    [Theory]
    [InlineData("snimka.mp4", TipMaterijala.Video)]
    [InlineData("rad.pdf", TipMaterijala.Pdf)]
    [InlineData("fotka.jpg", TipMaterijala.Slika)]
    public async Task DodajDatotekuAsync_odreduje_tip_po_nastavku(string naziv, TipMaterijala ocekivani)
    {
        using var baza = new TestBaza();
        var servis = Servis(baza, Pohrana($"/materijali/x{Path.GetExtension(naziv)}", naziv).Object);

        await servis.DodajDatotekuAsync(baza.Projekt.Id, baza.Ana.Id, Sadrzaj(), naziv, 1024);

        var materijal = await baza.Db.Materijali.SingleAsync(m => m.ProjektId == baza.Projekt.Id);
        Assert.Equal(ocekivani, materijal.Tip);
    }

    [Fact]
    public async Task DodajDatotekuAsync_prvom_materijalu_daje_redoslijed_jedan()
    {
        using var baza = new TestBaza();
        var servis = Servis(baza, Pohrana().Object);

        await servis.DodajDatotekuAsync(baza.Projekt.Id, baza.Ana.Id, Sadrzaj(), "slika.png", 1024);

        var materijal = await baza.Db.Materijali.SingleAsync(m => m.ProjektId == baza.Projekt.Id);
        Assert.Equal(1, materijal.Redoslijed);
    }

    [Fact]
    public async Task DodajDatotekuAsync_svaki_sljedeci_materijal_dobiva_veci_redoslijed()
    {
        using var baza = new TestBaza();
        var servis = Servis(baza, Pohrana().Object);

        await servis.DodajDatotekuAsync(baza.Projekt.Id, baza.Ana.Id, Sadrzaj(), "prva.png", 1024);
        await servis.DodajDatotekuAsync(baza.Projekt.Id, baza.Ana.Id, Sadrzaj(), "druga.png", 1024);

        var redoslijedi = await baza.Db.Materijali
            .Where(m => m.ProjektId == baza.Projekt.Id)
            .OrderBy(m => m.Redoslijed)
            .Select(m => m.Redoslijed)
            .ToListAsync();

        Assert.Equal(new[] { 1, 2 }, redoslijedi);
    }

    [Fact]
    public async Task DodajDatotekuAsync_na_tudi_projekt_ne_dira_pohranu()
    {
        using var baza = new TestBaza();
        var pohrana = Pohrana();
        var servis = Servis(baza, pohrana.Object);

        var rezultat = await servis.DodajDatotekuAsync(
            baza.Projekt.Id, baza.Ivan.Id, Sadrzaj(), "slika.png", 1024);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Projekt ne postoji ili nije tvoj.", rezultat.Greska);
        pohrana.Verify(p => p.SpremiAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task DodajDatotekuAsync_kad_pravilo_padne_ne_sprema_nista()
    {
        using var baza = new TestBaza();
        var pohrana = Pohrana();
        var servis = Servis(baza, pohrana.Object, PraviloKojePada("Nedopušten format.").Object);

        var rezultat = await servis.DodajDatotekuAsync(
            baza.Projekt.Id, baza.Ana.Id, Sadrzaj(), "virus.exe", 1024);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Nedopušten format.", rezultat.Greska);
        pohrana.Verify(p => p.SpremiAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        Assert.Empty(baza.Db.Materijali);
    }

    [Fact]
    public async Task DodajDatotekuAsync_staje_na_prvom_pravilu_koje_padne()
    {
        using var baza = new TestBaza();
        var drugo = PraviloKojeProde();

        var servis = Servis(baza, Pohrana().Object, PraviloKojePada("Prva greska.").Object, drugo.Object);
        await servis.DodajDatotekuAsync(baza.Projekt.Id, baza.Ana.Id, Sadrzaj(), "a.png", 1024);

        drugo.Verify(p => p.Provjeri(It.IsAny<PredlozenaDatoteka>()), Times.Never);
    }

    [Fact]
    public async Task DodajDatotekuAsync_pravilu_predaje_naziv_i_velicinu_datoteke()
    {
        using var baza = new TestBaza();
        var pravilo = PraviloKojeProde();

        var servis = Servis(baza, Pohrana().Object, pravilo.Object);
        await servis.DodajDatotekuAsync(baza.Projekt.Id, baza.Ana.Id, Sadrzaj(), "slika.png", 2048);

        pravilo.Verify(p => p.Provjeri(new PredlozenaDatoteka("slika.png", 2048)), Times.Once);
    }

    // ---------- poveznice ----------

    [Theory]
    [InlineData("https://github.com/tim4/studenthub")]
    [InlineData("http://example.com/repo")]
    public async Task DodajPoveznicuAsync_prihvaca_http_i_https(string poveznica)
    {
        using var baza = new TestBaza();
        var servis = Servis(baza, Pohrana().Object);

        var rezultat = await servis.DodajPoveznicuAsync(baza.Projekt.Id, baza.Ana.Id, poveznica, "Repozitorij");

        Assert.True(rezultat.Uspjeh);

        var materijal = await baza.Db.Materijali.SingleAsync(m => m.ProjektId == baza.Projekt.Id);
        Assert.Equal(TipMaterijala.Repozitorij, materijal.Tip);
        Assert.Equal("Repozitorij", materijal.NazivDatoteke);
    }

    [Theory]
    [InlineData("github.com/tim4")]
    [InlineData("ftp://example.com/datoteka")]
    [InlineData("")]
    public async Task DodajPoveznicuAsync_odbija_sve_osim_http_i_https(string poveznica)
    {
        using var baza = new TestBaza();
        var servis = Servis(baza, Pohrana().Object);

        var rezultat = await servis.DodajPoveznicuAsync(baza.Projekt.Id, baza.Ana.Id, poveznica, null);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Poveznica mora počinjati s http:// ili https://.", rezultat.Greska);
        Assert.Empty(baza.Db.Materijali);
    }

    [Fact]
    public async Task DodajPoveznicuAsync_bez_opisa_uzima_domenu_kao_naziv()
    {
        using var baza = new TestBaza();
        var servis = Servis(baza, Pohrana().Object);

        await servis.DodajPoveznicuAsync(baza.Projekt.Id, baza.Ana.Id, "https://github.com/tim4", "  ");

        var materijal = await baza.Db.Materijali.SingleAsync(m => m.ProjektId == baza.Projekt.Id);
        Assert.Equal("github.com", materijal.NazivDatoteke);
    }

    [Fact]
    public async Task DodajPoveznicuAsync_na_tudi_projekt_nije_dopusteno()
    {
        using var baza = new TestBaza();
        var servis = Servis(baza, Pohrana().Object);

        var rezultat = await servis.DodajPoveznicuAsync(
            baza.Projekt.Id, baza.Ivan.Id, "https://github.com/tim4", null);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Projekt ne postoji ili nije tvoj.", rezultat.Greska);
    }

    // ---------- brisanje ----------

    [Fact]
    public async Task ObrisiAsync_brise_zapis_i_datoteku_iz_pohrane()
    {
        using var baza = new TestBaza();
        var pohrana = Pohrana();
        var servis = Servis(baza, pohrana.Object);

        await servis.DodajDatotekuAsync(baza.Projekt.Id, baza.Ana.Id, Sadrzaj(), "slika.png", 1024);
        var materijalId = (await baza.Db.Materijali.SingleAsync()).Id;

        var rezultat = await servis.ObrisiAsync(materijalId, baza.Ana.Id);

        Assert.True(rezultat.Uspjeh);
        Assert.Empty(baza.Db.Materijali);
        pohrana.Verify(p => p.ObrisiAsync("/materijali/abc.png"), Times.Once);
    }

    [Fact]
    public async Task ObrisiAsync_za_poveznicu_ne_dira_pohranu()
    {
        using var baza = new TestBaza();
        var pohrana = Pohrana();
        var servis = Servis(baza, pohrana.Object);

        await servis.DodajPoveznicuAsync(baza.Projekt.Id, baza.Ana.Id, "https://github.com/tim4", null);
        var materijalId = (await baza.Db.Materijali.SingleAsync()).Id;

        var rezultat = await servis.ObrisiAsync(materijalId, baza.Ana.Id);

        Assert.True(rezultat.Uspjeh);
        pohrana.Verify(p => p.ObrisiAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ObrisiAsync_za_nepostojeci_materijal_vraca_gresku()
    {
        using var baza = new TestBaza();
        var servis = Servis(baza, Pohrana().Object);

        var rezultat = await servis.ObrisiAsync(9999, baza.Ana.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Materijal ne postoji ili nije tvoj.", rezultat.Greska);
    }
}
