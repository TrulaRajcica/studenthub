using Microsoft.AspNetCore.Mvc;
using Moq;
using StudentHub.Web.Controllers;
using StudentHub.Web.Services.Vjestine;
using StudentHub.Web.ViewModels;

namespace StudentHub.Tests;

/// <summary>Jedinicni testovi VjestineControllera (TIM4-204).</summary>
public class VjestineKontrolerTesti
{
    private readonly Mock<IKatalogVjestina> _katalog = new();
    private readonly Mock<IVjestineKorisnikaCitanje> _citanje = new();
    private readonly Mock<IVjestineKorisnikaUredivanje> _uredivanje = new();

    private VjestineController Kontroler(int? id = 1) =>
        new VjestineController(_katalog.Object, _citanje.Object, _uredivanje.Object, Modul1Dubleri.Prijavljen(id).Object)
            .SKontekstom();

    [Fact]
    public async Task BezPrijave_TraziPrijavu()
    {
        Assert.IsType<ChallengeResult>(await Kontroler(null).Index());
        Assert.IsType<ChallengeResult>(await Kontroler(null).Spremi(null));
    }

    [Fact]
    public async Task Index_OznacavaOdabrane()
    {
        _katalog.Setup(k => k.SveAsync())
            .ReturnsAsync(new[] { new VjestinaStavka(1, "A"), new VjestinaStavka(2, "B") });
        _citanje.Setup(c => c.DohvatiAsync(1))
            .ReturnsAsync(new SazetakVjestina(new[] { new VjestinaStavka(2, "B") }));

        var pogled = Assert.IsType<ViewResult>(await Kontroler().Index());

        var model = Assert.IsType<VjestineViewModel>(pogled.Model);
        Assert.Equal(new[] { false, true }, model.Stavke.Select(s => s.Odabrana));
        Assert.True(model.UlaziUPreporuke);
    }

    [Fact]
    public async Task Spremi_NullZnaciUkloniSve()
    {
        _uredivanje.Setup(u => u.SpremiAsync(1, It.Is<IReadOnlyCollection<int>>(c => c.Count == 0)))
            .ReturnsAsync(RezultatVjestina.Ok);
        var kontroler = Kontroler();

        Assert.IsType<RedirectToActionResult>(await kontroler.Spremi(null));

        Assert.NotNull(kontroler.Poruka());
    }

    [Fact]
    public async Task Spremi_GreskaSePrikazuje()
    {
        _uredivanje.Setup(u => u.SpremiAsync(1, It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync(RezultatVjestina.Problem("Ne ide."));
        var kontroler = Kontroler();

        await kontroler.Spremi(new[] { 99 });

        Assert.Equal("Ne ide.", kontroler.Greska());
    }
}
