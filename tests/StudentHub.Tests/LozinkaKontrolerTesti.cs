using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Options;
using Moq;
using StudentHub.Web.Controllers;
using StudentHub.Web.Services.Racun;
using StudentHub.Web.ViewModels;

namespace StudentHub.Tests;

/// <summary>Jedinicni testovi LozinkaControllera (TIM4-204).</summary>
public class LozinkaKontrolerTesti
{
    private readonly Mock<IZahtjevZaObnovu> _zahtjev = new();
    private readonly Mock<IPostavljanjeNoveLozinke> _nova = new();
    private readonly Mock<IUrlHelper> _url = new();

    private LozinkaController Kontroler(string? javniUrl = null)
    {
        var kontroler = new LozinkaController(_zahtjev.Object, _nova.Object,
            Options.Create(new ObnovaLozinkeOpcije { JavniUrl = javniUrl })).SKontekstom();
        _url.Setup(u => u.Action(It.IsAny<UrlActionContext>())).Returns("/Lozinka/Nova?token=abc");
        kontroler.Url = _url.Object;
        kontroler.Request.Scheme = "https";
        kontroler.Request.Host = new HostString("lokalno.test");
        return kontroler;
    }

    private static NovaLozinkaViewModel NoviPodaci() =>
        new() { Token = "abc", Lozinka = "Lozinka1", PotvrdaLozinke = "Lozinka1" };

    [Fact]
    public void Get_PoglediZahtjeva()
    {
        var pogled = Assert.IsType<ViewResult>(Kontroler().Zaboravljena());

        Assert.IsType<ZaboravljenaLozinkaViewModel>(pogled.Model);
        Assert.IsType<ViewResult>(Kontroler().ZahtjevPoslan());
    }

    [Fact]
    public async Task Zaboravljena_NeispravanObrazacNeZoveServis()
    {
        var kontroler = Kontroler();
        kontroler.ModelState.AddModelError("Email", "Neispravno.");

        Assert.IsType<ViewResult>(await kontroler.Zaboravljena(new ZaboravljenaLozinkaViewModel()));

        _zahtjev.Verify(z => z.ZatraziAsync(It.IsAny<string>(), It.IsAny<Func<string, string>>()), Times.Never);
    }

    [Fact]
    public async Task Zaboravljena_NeuspjeloSlanjeSePrikazuje()
    {
        _zahtjev.Setup(z => z.ZatraziAsync("ana@test.hr", It.IsAny<Func<string, string>>()))
            .ReturnsAsync(RezultatRacuna.Problem(null, "Slanje nije uspjelo."));
        var kontroler = Kontroler();

        Assert.IsType<ViewResult>(
            await kontroler.Zaboravljena(new ZaboravljenaLozinkaViewModel { Email = "ana@test.hr" }));

        Assert.False(kontroler.ModelState.IsValid);
    }

    [Theory]
    [InlineData(null, "https://lokalno.test/Lozinka/Nova?token=abc")]
    [InlineData("https://javno.test/", "https://javno.test/Lozinka/Nova?token=abc")]
    public async Task Zaboravljena_PoveznicaSeGradiIzJavnogUrlaIliZahtjeva(string? javniUrl, string ocekivano)
    {
        string? poveznica = null;
        _zahtjev.Setup(z => z.ZatraziAsync(It.IsAny<string>(), It.IsAny<Func<string, string>>()))
            .Callback<string, Func<string, string>>((_, izradi) => poveznica = izradi("abc"))
            .ReturnsAsync(RezultatRacuna.Ok);

        var rezultat = Assert.IsType<RedirectToActionResult>(
            await Kontroler(javniUrl).Zaboravljena(new ZaboravljenaLozinkaViewModel { Email = "ana@test.hr" }));

        Assert.Equal("ZahtjevPoslan", rezultat.ActionName);
        Assert.Equal(ocekivano, poveznica);
    }

    [Fact]
    public async Task Nova_GetNevaljanToken()
    {
        var pogled = Assert.IsType<ViewResult>(await Kontroler().Nova("krivo"));

        Assert.Equal("NevaljanaPoveznica", pogled.ViewName);
    }

    [Fact]
    public async Task Nova_GetValjanTokenOtvaraObrazac()
    {
        _nova.Setup(n => n.JeValjanaAsync("abc")).ReturnsAsync(true);

        var pogled = Assert.IsType<ViewResult>(await Kontroler().Nova("abc"));

        Assert.Equal("abc", Assert.IsType<NovaLozinkaViewModel>(pogled.Model).Token);
    }

    [Fact]
    public async Task Nova_PostNeispravanObrazacNeZoveServis()
    {
        var kontroler = Kontroler();
        kontroler.ModelState.AddModelError("Lozinka", "Neispravno.");

        Assert.IsType<ViewResult>(await kontroler.Nova(NoviPodaci()));

        _nova.Verify(n => n.PostaviAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Nova_PostUspjehVodiNaPrijavu()
    {
        _nova.Setup(n => n.PostaviAsync("abc", "Lozinka1")).ReturnsAsync(RezultatRacuna.Ok);
        var kontroler = Kontroler();

        var rezultat = Assert.IsType<RedirectToActionResult>(await kontroler.Nova(NoviPodaci()));

        Assert.Equal("Racun", rezultat.ControllerName);
        Assert.NotNull(kontroler.Poruka());
    }

    [Fact]
    public async Task Nova_PostPotrosenaPoveznica()
    {
        _nova.Setup(n => n.PostaviAsync("abc", "Lozinka1")).ReturnsAsync(RezultatRacuna.Problem(null, "Isteklo."));

        var pogled = Assert.IsType<ViewResult>(await Kontroler().Nova(NoviPodaci()));

        Assert.Equal("NevaljanaPoveznica", pogled.ViewName);
    }

    [Fact]
    public async Task Nova_PostSlabaLozinkaIdeUzPolje()
    {
        _nova.Setup(n => n.PostaviAsync("abc", "Lozinka1")).ReturnsAsync(RezultatRacuna.Problem("Lozinka", "Slaba."));
        var kontroler = Kontroler();

        Assert.IsType<ViewResult>(await kontroler.Nova(NoviPodaci()));

        Assert.True(kontroler.ModelState.ContainsKey("Lozinka"));
    }
}
