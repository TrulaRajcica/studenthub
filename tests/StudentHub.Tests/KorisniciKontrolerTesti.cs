using Microsoft.AspNetCore.Mvc;
using Moq;
using StudentHub.Web.Controllers;
using StudentHub.Web.Services.Profil.Privatnost;
using StudentHub.Web.Services.Profil.Privatnost.Prikaz;
using StudentHub.Web.ViewModels;

namespace StudentHub.Tests;

/// <summary>Jedinicni testovi KorisniciControllera (TIM4-204).</summary>
public class KorisniciKontrolerTesti
{
    private readonly Mock<IPregledProfila> _pregled = new();
    private readonly Mock<IPretragaKorisnika> _pretraga = new();

    private KorisniciController Kontroler(int? gledatelj) =>
        new KorisniciController(_pregled.Object, _pretraga.Object, Modul1Dubleri.Prijavljen(gledatelj).Object)
            .SKontekstom();

    [Fact]
    public async Task Index_ProsljedujeUpitIGledatelja()
    {
        IReadOnlyList<IPrikazProfila> nadeni = new[] { Mock.Of<IPrikazProfila>() };
        _pretraga.Setup(p => p.TraziAsync("ana", 2)).ReturnsAsync(nadeni);

        var pogled = Assert.IsType<ViewResult>(await Kontroler(2).Index("ana"));

        var model = Assert.IsType<PretragaKorisnikaViewModel>(pogled.Model);
        Assert.Equal("ana", model.Upit);
        Assert.Same(nadeni, model.Rezultati);
    }

    [Fact]
    public async Task Profil_VlastitiIdPreusmjeravaNaSvojProfil()
    {
        var rezultat = Assert.IsType<RedirectToActionResult>(await Kontroler(5).Profil(5));

        Assert.Equal("Profil", rezultat.ControllerName);
        _pregled.Verify(p => p.PregledajAsync(It.IsAny<int>(), It.IsAny<int?>()), Times.Never);
    }

    [Fact]
    public async Task Profil_VidljivVracaPrikaz()
    {
        var prikaz = Mock.Of<IPrikazProfila>();
        _pregled.Setup(p => p.PregledajAsync(5, null)).ReturnsAsync(new RezultatPregleda(StatusPregleda.Ok, prikaz));

        var pogled = Assert.IsType<ViewResult>(await Kontroler(null).Profil(5));

        Assert.Same(prikaz, pogled.Model);
    }

    [Theory]
    [InlineData(StatusPregleda.ZahtijevaPrijavu, typeof(ChallengeResult))]
    [InlineData(StatusPregleda.NijePronadjen, typeof(NotFoundResult))]
    [InlineData(StatusPregleda.Nedostupan, typeof(NotFoundResult))]
    public async Task Profil_OstaliStatusi(StatusPregleda status, Type ocekivano)
    {
        _pregled.Setup(p => p.PregledajAsync(5, 2)).ReturnsAsync(RezultatPregleda.Bez(status));

        Assert.IsType(ocekivano, await Kontroler(2).Profil(5));
    }
}
