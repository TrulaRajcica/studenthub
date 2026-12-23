using Microsoft.AspNetCore.Mvc;
using Moq;
using StudentHub.Web.Controllers;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Profil;
using StudentHub.Web.Services.Profil.Privatnost;
using StudentHub.Web.ViewModels;

namespace StudentHub.Tests;

/// <summary>Jedinicni testovi PrivatnostControllera (TIM4-204).</summary>
public class PrivatnostKontrolerTesti
{
    private readonly Mock<IPostavkePrivatnosti> _postavke = new();
    private readonly Mock<IKatalogRazinaVidljivosti> _katalog = new();
    private readonly IReadOnlyList<OpisRazine> _razine = new[] { new OpisRazine(RazinaVidljivosti.Javno, "Javno", "Vide svi.") };

    private static readonly PostavkeVidljivosti Postavke = new(
        RazinaVidljivosti.Privatno, RazinaVidljivosti.SamoPrijavljeni,
        RazinaVidljivosti.SamoSuradnici, RazinaVidljivosti.Javno);

    private PrivatnostController Kontroler(int? id)
    {
        _katalog.Setup(k => k.Razine).Returns(_razine);
        return new PrivatnostController(_postavke.Object, _katalog.Object, Modul1Dubleri.Prijavljen(id).Object)
            .SKontekstom();
    }

    [Fact]
    public async Task BezPrijave_ObjeAkcijeTrazePrijavu()
    {
        Assert.IsType<ChallengeResult>(await Kontroler(null).Index());
        Assert.IsType<ChallengeResult>(await Kontroler(null).Index(new PrivatnostViewModel()));

        _postavke.Verify(p => p.SpremiAsync(It.IsAny<int>(), It.IsAny<PostavkeVidljivosti>()), Times.Never);
    }

    [Fact]
    public async Task Get_NepostojeciKorisnikJe404() =>
        Assert.IsType<NotFoundResult>(await Kontroler(9).Index());

    [Fact]
    public async Task Get_PuniObrazacPostavkamaIRazinama()
    {
        _postavke.Setup(p => p.DohvatiAsync(1)).ReturnsAsync(Postavke);

        var pogled = Assert.IsType<ViewResult>(await Kontroler(1).Index());

        var model = Assert.IsType<PrivatnostViewModel>(pogled.Model);
        Assert.Equal(Postavke, model.UPostavke());
        Assert.Same(_razine, model.Razine);
    }

    [Fact]
    public async Task Post_GreskaVracaObrazacSRazinama()
    {
        _postavke.Setup(p => p.SpremiAsync(1, Postavke)).ReturnsAsync(RezultatProfila.Problem("Ne ide."));
        var kontroler = Kontroler(1);

        var pogled = Assert.IsType<ViewResult>(
            await kontroler.Index(PrivatnostViewModel.Iz(Postavke, Array.Empty<OpisRazine>())));

        Assert.False(kontroler.ModelState.IsValid);
        Assert.Same(_razine, Assert.IsType<PrivatnostViewModel>(pogled.Model).Razine);
    }

    [Fact]
    public async Task Post_UspjehPreusmjeravaSPorukom()
    {
        _postavke.Setup(p => p.SpremiAsync(1, Postavke)).ReturnsAsync(RezultatProfila.Ok);
        var kontroler = Kontroler(1);

        var rezultat = Assert.IsType<RedirectToActionResult>(
            await kontroler.Index(PrivatnostViewModel.Iz(Postavke, _razine)));

        Assert.Equal("Index", rezultat.ActionName);
        Assert.NotNull(kontroler.Poruka());
    }
}
