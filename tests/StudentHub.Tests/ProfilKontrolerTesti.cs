using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using StudentHub.Web.Controllers;
using StudentHub.Web.Models;
using StudentHub.Web.Services;
using StudentHub.Web.Services.Profil;
using StudentHub.Web.Services.Racun;
using StudentHub.Web.Services.Vjestine;
using StudentHub.Web.ViewModels;

namespace StudentHub.Tests;

/// <summary>Jedinicni testovi ProfilControllera (TIM4-204).</summary>
public class ProfilKontrolerTesti
{
    private readonly Mock<IProfilCitanje> _citanje = new();
    private readonly Mock<IUredivanjeProfila> _uredivanje = new();
    private readonly Mock<IProfilnaSlika> _slika = new();
    private readonly Mock<IVjestineKorisnikaCitanje> _vjestine = new();
    private readonly Mock<ISesijaKorisnika> _sesija = new();
    private Mock<ITrenutniKorisnik> _korisnik = new();

    private static readonly PodaciProfila Ana =
        new(1, "Ana", "Marić", "ana@test.hr", "Bio", "/profilne-slike/a.png", DateTime.UtcNow);

    private ProfilController Kontroler(int? id = 1)
    {
        _korisnik = Modul1Dubleri.Prijavljen(id);
        return new ProfilController(_citanje.Object, _uredivanje.Object, _slika.Object,
            _vjestine.Object, _korisnik.Object, _sesija.Object).SKontekstom();
    }

    private static UrediProfilViewModel Obrazac() => new() { Ime = "Ana", Prezime = "Marić", Biografija = "Bio" };

    private static IFormFile Datoteka(int duljina) =>
        new FormFile(new MemoryStream(new byte[duljina]), 0, duljina, "slika", "a.png");

    [Fact]
    public async Task BezPrijave_SveAkcijeTrazePrijavu()
    {
        var k = Kontroler(null);

        Assert.IsType<ChallengeResult>(await k.Index());
        Assert.IsType<ChallengeResult>(await k.Uredi());
        Assert.IsType<ChallengeResult>(await k.Uredi(Obrazac()));
        Assert.IsType<ChallengeResult>(await k.Slika(null));
        Assert.IsType<ChallengeResult>(await k.UkloniSliku());
    }

    [Fact]
    public async Task NepostojeciKorisnikJe404()
    {
        Assert.IsType<NotFoundResult>(await Kontroler().Index());
        Assert.IsType<NotFoundResult>(await Kontroler().Uredi());
    }

    [Fact]
    public async Task Index_SpajaProfilIVjestine()
    {
        var sazetak = new SazetakVjestina(Array.Empty<VjestinaStavka>());
        _citanje.Setup(c => c.DohvatiAsync(1)).ReturnsAsync(Ana);
        _vjestine.Setup(v => v.DohvatiAsync(1)).ReturnsAsync(sazetak);

        var pogled = Assert.IsType<ViewResult>(await Kontroler().Index());

        var model = Assert.IsType<ProfilPrikazViewModel>(pogled.Model);
        Assert.Same(Ana, model.Profil);
        Assert.Same(sazetak, model.Vjestine);
    }

    [Fact]
    public async Task Uredi_GetPuniObrazac()
    {
        _citanje.Setup(c => c.DohvatiAsync(1)).ReturnsAsync(Ana);

        var pogled = Assert.IsType<ViewResult>(await Kontroler().Uredi());

        var model = Assert.IsType<UrediProfilViewModel>(pogled.Model);
        Assert.Equal("ana@test.hr", model.Email);
        Assert.Equal("/profilne-slike/a.png", model.ProfilnaSlikaUrl);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Uredi_NeispravanObrazacVracaPodatkeZaPrikaz(bool profilPostoji)
    {
        _citanje.Setup(c => c.DohvatiAsync(1)).ReturnsAsync(profilPostoji ? Ana : null);
        var kontroler = Kontroler();
        kontroler.ModelState.AddModelError("Ime", "Unesite ime.");

        var pogled = Assert.IsType<ViewResult>(await kontroler.Uredi(Obrazac()));

        var model = Assert.IsType<UrediProfilViewModel>(pogled.Model);
        Assert.Equal(profilPostoji ? "ana@test.hr" : "", model.Email);
        _uredivanje.Verify(u => u.SpremiAsync(It.IsAny<int>(), It.IsAny<IzmjenaProfila>()), Times.Never);
    }

    [Fact]
    public async Task Uredi_GreskaServisaSePrikazuje()
    {
        _uredivanje.Setup(u => u.SpremiAsync(1, It.IsAny<IzmjenaProfila>()))
            .ReturnsAsync(RezultatProfila.Problem("Ne ide."));
        var kontroler = Kontroler();

        Assert.IsType<ViewResult>(await kontroler.Uredi(Obrazac()));

        Assert.False(kontroler.ModelState.IsValid);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Uredi_UspjehOsvjezavaSesijuSamoAkoKorisnikPostoji(bool postoji)
    {
        _uredivanje.Setup(u => u.SpremiAsync(1, new IzmjenaProfila("Ana", "Marić", "Bio")))
            .ReturnsAsync(RezultatProfila.Ok);
        var kontroler = Kontroler();
        _korisnik.Setup(k => k.DohvatiAsync()).ReturnsAsync(postoji ? new Korisnik { Id = 1 } : null);

        Assert.IsType<RedirectToActionResult>(await kontroler.Uredi(Obrazac()));

        _sesija.Verify(s => s.PrijaviAsync(It.IsAny<Korisnik>()), postoji ? Times.Once() : Times.Never());
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public async Task Slika_BezDatotekeJavljaGresku(int? duljina)
    {
        var kontroler = Kontroler();

        await kontroler.Slika(duljina is int d ? Datoteka(d) : null);

        Assert.Equal("Odaberi sliku prije slanja.", kontroler.Greska());
        _slika.Verify(s => s.PostaviAsync(It.IsAny<int>(), It.IsAny<Stream>(), It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Slika_PrikazujeIshodServisa(bool uspjeh)
    {
        _slika.Setup(s => s.PostaviAsync(1, It.IsAny<Stream>(), "a.png"))
            .ReturnsAsync(uspjeh ? RezultatProfila.Ok : RezultatProfila.Problem("Ne ide."));
        var kontroler = Kontroler();

        await kontroler.Slika(Datoteka(10));

        Assert.Equal(uspjeh, kontroler.Poruka() is not null);
        Assert.Equal(uspjeh ? null : "Ne ide.", kontroler.Greska());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UkloniSliku_PrikazujeIshodServisa(bool uspjeh)
    {
        _slika.Setup(s => s.UkloniAsync(1))
            .ReturnsAsync(uspjeh ? RezultatProfila.Ok : RezultatProfila.Problem("Ne ide."));
        var kontroler = Kontroler();

        await kontroler.UkloniSliku();

        Assert.Equal(uspjeh, kontroler.Poruka() is not null);
        Assert.Equal(uspjeh ? null : "Ne ide.", kontroler.Greska());
    }
}
