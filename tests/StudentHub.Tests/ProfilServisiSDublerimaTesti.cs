using Microsoft.EntityFrameworkCore;
using Moq;
using StudentHub.Web.Services.Pohrana;
using StudentHub.Web.Services.Profil;
using StudentHub.Web.Services.Vjestine;

namespace StudentHub.Tests;

/// <summary>Services/Profil i Services/Vjestine s mockiranom pohranom i pravilima (TIM4-204).</summary>
public class ProfilServisiSDublerimaTesti
{
    private readonly Mock<IPohranaDatoteka> _pohrana = new();

    private ProfilnaSlikaServis Servis(TestBaza b, params IPraviloSlike[] pravila) => new(b.Db, _pohrana.Object, pravila);

    [Fact]
    public async Task Slika_NepostojeciKorisnik()
    {
        using var b = new TestBaza();

        Assert.False((await Servis(b).PostaviAsync(9999, new MemoryStream(new byte[1]), "a.png")).Uspjeh);
        Assert.False((await Servis(b).UkloniAsync(9999)).Uspjeh);
    }

    [Fact]
    public async Task Slika_IznadTvrdeGraniceNeDolaziDoPravila()
    {
        using var b = new TestBaza();
        var pravilo = new Mock<IPraviloSlike>();

        var rezultat = await Servis(b, pravilo.Object)
            .PostaviAsync(b.Ana.Id, new MemoryStream(new byte[10 * 1024 * 1024 + 1]), "a.png");

        Assert.False(rezultat.Uspjeh);
        pravilo.Verify(p => p.Provjeri(It.IsAny<PredlozenaSlika>()), Times.Never);
    }

    [Fact]
    public async Task Slika_StajeNaPrvomPraviluKojeOdbije()
    {
        using var b = new TestBaza();
        var prvo = new Mock<IPraviloSlike>();
        prvo.Setup(p => p.Provjeri(It.IsAny<PredlozenaSlika>())).Returns("Ne ide.");
        var drugo = new Mock<IPraviloSlike>();

        var rezultat = await Servis(b, prvo.Object, drugo.Object)
            .PostaviAsync(b.Ana.Id, new MemoryStream(new byte[3]), "a.png");

        Assert.Equal("Ne ide.", rezultat.Greska);
        drugo.Verify(p => p.Provjeri(It.IsAny<PredlozenaSlika>()), Times.Never);
        _pohrana.Verify(p => p.SpremiAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Slika_AkoSpremanjeUBazuPadneDatotekaSeBrise()
    {
        using var b = new TestBaza();
        _pohrana.Setup(p => p.SpremiAsync(It.IsAny<Stream>(), "a.png", It.IsAny<string>()))
            .Returns(async () =>
            {
                // Korisnik nestaje dok se datoteka sprema (Ivan nema projekata, smije se obrisati).
                await b.Db.Korisnici.Where(k => k.Id == b.Ivan.Id).ExecuteDeleteAsync();
                return new SpremljenaDatoteka("/profilne-slike/x.png", "a.png", 3);
            });

        await Assert.ThrowsAnyAsync<DbUpdateException>(() =>
            Servis(b).PostaviAsync(b.Ivan.Id, new MemoryStream(new byte[3]), "a.png"));

        _pohrana.Verify(p => p.ObrisiAsync("/profilne-slike/x.png"), Times.Once);
    }

    [Theory]
    [InlineData(null, "Marić", 0)]
    [InlineData("Ana", null, 0)]
    [InlineData("Ana", "DUGO", 0)]
    [InlineData("Ana", "Marić", 501)]
    public async Task Uredivanje_Granice(string? ime, string? prezime, int duljinaBiografije)
    {
        using var b = new TestBaza();
        if (prezime == "DUGO") prezime = new string('a', ProfilGranice.Prezime + 1);

        var rezultat = await new UredivanjeProfilaServis(b.Db).SpremiAsync(b.Ana.Id,
            new IzmjenaProfila(ime!, prezime!, new string('b', duljinaBiografije)));

        Assert.False(rezultat.Uspjeh);
    }

    [Theory]
    [InlineData("Ana", "Marić", "AM")]
    [InlineData("", "Marić", "M")]
    [InlineData("Ana", "", "A")]
    public void Inicijali(string ime, string prezime, string ocekivano) =>
        Assert.Equal(ocekivano, new PodaciProfila(1, ime, prezime, "a@t.hr", null, null, DateTime.UtcNow).Inicijali);

    [Fact]
    public async Task Vjestine_PraviloKojeOdbijeZaustavljaSljedece()
    {
        using var b = new TestBaza();
        var prvo = new Mock<IPraviloOdabiraVjestina>();
        prvo.Setup(p => p.ProvjeriAsync(It.IsAny<OdabirVjestina>())).ReturnsAsync("Ne ide.");
        var drugo = new Mock<IPraviloOdabiraVjestina>();

        var rezultat = await new VjestineKorisnikaServis(b.Db, new[] { prvo.Object, drugo.Object })
            .SpremiAsync(b.Ana.Id, new[] { 1 });

        Assert.Equal("Ne ide.", rezultat.Greska);
        drugo.Verify(p => p.ProvjeriAsync(It.IsAny<OdabirVjestina>()), Times.Never);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public async Task PraviloVjestina_PitaKatalog(int trazena, bool prolazi)
    {
        var katalog = new Mock<IKatalogVjestina>();
        katalog.Setup(k => k.SveAsync()).ReturnsAsync(new[] { new VjestinaStavka(1, "A") });

        var greska = await new SveVjestineMorajuPostojati(katalog.Object)
            .ProvjeriAsync(new OdabirVjestina(1, new HashSet<int> { trazena }));

        Assert.Equal(prolazi, greska is null);
    }
}
