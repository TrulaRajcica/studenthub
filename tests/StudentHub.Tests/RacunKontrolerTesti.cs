using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Moq;
using StudentHub.Web.Controllers;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Racun;
using StudentHub.Web.ViewModels;

namespace StudentHub.Tests;

/// <summary>Jedinicni testovi RacunControllera: sva tri servisa su mockovi (TIM4-204).</summary>
public class RacunKontrolerTesti
{
    private readonly Mock<IRegistracija> _registracija = new();
    private readonly Mock<IAutentifikacija> _autentifikacija = new();
    private readonly Mock<ISesijaKorisnika> _sesija = new();
    private readonly Mock<IUrlHelper> _url = new();

    private RacunController Kontroler()
    {
        var kontroler = new RacunController(_registracija.Object, _autentifikacija.Object, _sesija.Object).SKontekstom();
        kontroler.Url = _url.Object;
        return kontroler;
    }

    private static RegistracijaViewModel Obrazac() =>
        new() { Ime = "Marko", Prezime = "Horvat", Email = "marko@test.hr", Lozinka = "Lozinka1" };

    private static PrijavaViewModel Podaci(string? returnUrl = null) =>
        new() { Email = "ana@test.hr", Lozinka = "Lozinka1", ReturnUrl = returnUrl };

    private void PrijavaUspijeva() =>
        _autentifikacija.Setup(a => a.ProvjeriAsync("ana@test.hr", "Lozinka1"))
            .ReturnsAsync(new Korisnik { Id = 1 });

    [Fact]
    public void Registracija_GetVracaPrazanObrazac()
    {
        var pogled = Assert.IsType<ViewResult>(Kontroler().Registracija());

        Assert.IsType<RegistracijaViewModel>(pogled.Model);
    }

    [Fact]
    public async Task Registracija_NeispravanObrazacNeZoveServis()
    {
        var kontroler = Kontroler();
        kontroler.ModelState.AddModelError("Ime", "Unesite ime.");

        Assert.IsType<ViewResult>(await kontroler.Registracija(Obrazac()));

        _registracija.Verify(r => r.RegistrirajAsync(It.IsAny<PodaciRegistracije>()), Times.Never);
    }

    [Theory]
    [InlineData("Email", "Email")]
    [InlineData(null, "")]
    public async Task Registracija_GreskaServisaSePrikazujeUzPolje(string? polje, string kljuc)
    {
        _registracija.Setup(r => r.RegistrirajAsync(It.IsAny<PodaciRegistracije>()))
            .ReturnsAsync(RezultatRacuna.Problem(polje, "Ne ide."));
        var kontroler = Kontroler();

        Assert.IsType<ViewResult>(await kontroler.Registracija(Obrazac()));

        Assert.Equal("Ne ide.", kontroler.ModelState[kljuc]!.Errors.Single().ErrorMessage);
    }

    [Fact]
    public async Task Registracija_UspjehPreusmjerava()
    {
        _registracija.Setup(r => r.RegistrirajAsync(new PodaciRegistracije("Marko", "Horvat", "marko@test.hr", "Lozinka1")))
            .ReturnsAsync(RezultatRacuna.Ok);

        var rezultat = Assert.IsType<RedirectToActionResult>(await Kontroler().Registracija(Obrazac()));

        Assert.Equal("RegistracijaUspjesna", rezultat.ActionName);
    }

    [Fact]
    public void RegistracijaUspjesna_VracaPogled() =>
        Assert.IsType<ViewResult>(Kontroler().RegistracijaUspjesna());

    [Fact]
    public void Prijava_GetPosjetiteljuPamtiReturnUrl()
    {
        var pogled = Assert.IsType<ViewResult>(Kontroler().Prijava("/Profil"));

        Assert.Equal("/Profil", Assert.IsType<PrijavaViewModel>(pogled.Model).ReturnUrl);
    }

    [Fact]
    public void Prijava_GetPrijavljenogSaljeNaProjekte()
    {
        var kontroler = Kontroler();
        kontroler.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity("test"));

        var rezultat = Assert.IsType<RedirectToActionResult>(kontroler.Prijava((string?)null));

        Assert.Equal("Projekti", rezultat.ControllerName);
    }

    [Fact]
    public async Task Prijava_NeispravanObrazacNeProvjeravaLozinku()
    {
        var kontroler = Kontroler();
        kontroler.ModelState.AddModelError("Email", "Unesite e-mail adresu.");

        Assert.IsType<ViewResult>(await kontroler.Prijava(Podaci()));

        _autentifikacija.Verify(a => a.ProvjeriAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Prijava_NeuspjelaNeOtvaraSesiju()
    {
        var kontroler = Kontroler();

        Assert.IsType<ViewResult>(await kontroler.Prijava(Podaci()));

        Assert.False(kontroler.ModelState.IsValid);
        _sesija.Verify(s => s.PrijaviAsync(It.IsAny<Korisnik>()), Times.Never);
    }

    [Fact]
    public async Task Prijava_LokalniReturnUrlSePostuje()
    {
        PrijavaUspijeva();
        _url.Setup(u => u.IsLocalUrl("/Profil")).Returns(true);

        var rezultat = Assert.IsType<LocalRedirectResult>(await Kontroler().Prijava(Podaci("/Profil")));

        Assert.Equal("/Profil", rezultat.Url);
        _sesija.Verify(s => s.PrijaviAsync(It.IsAny<Korisnik>()), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://zlonamjerno.example")]
    public async Task Prijava_BezLokalnogReturnUrlaIdeNaProjekte(string? returnUrl)
    {
        PrijavaUspijeva();

        var rezultat = Assert.IsType<RedirectToActionResult>(await Kontroler().Prijava(Podaci(returnUrl)));

        Assert.Equal("Projekti", rezultat.ControllerName);
    }

    [Fact]
    public async Task Odjava_ZatvaraSesiju()
    {
        var rezultat = Assert.IsType<RedirectToActionResult>(await Kontroler().Odjava());

        Assert.Equal("Home", rezultat.ControllerName);
        _sesija.Verify(s => s.OdjaviAsync(), Times.Once);
    }
}
