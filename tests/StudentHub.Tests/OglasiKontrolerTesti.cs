using Microsoft.AspNetCore.Mvc;
using Moq;
using StudentHub.Web.Controllers;
using StudentHub.Web.Models;
using StudentHub.Web.Services;
using StudentHub.Web.Services.Oglasi;
using StudentHub.Web.Services.Vjestine;
using StudentHub.Web.ViewModels;

namespace StudentHub.Tests;

/// <summary>
/// Jedinicni testovi OglasiControllera (TIM4-206, modul 3).
///
/// Citanje, pisanje, katalog vjestina i prijavljeni korisnik su dvojnici (Moq). Kontroler
/// ne zna ni jedno poslovno pravilo, pa se ovdje provjerava samo njegov dio posla:
/// da neprijavljenog i tudji projekt zaustavi prije servisa, da gresku pravila stavi na
/// polje koje je servis naveo i da popis vjestina ponovno napuni prije ponovnog prikaza
/// obrasca - jer taj popis ne dolazi s klijenta.
/// </summary>
public class OglasiKontrolerTesti
{
    private readonly Mock<IOglasiCitanje> _citanje = new();
    private readonly Mock<IOglasiPisanje> _pisanje = new();
    private readonly Mock<IKatalogVjestina> _vjestine = new();
    private readonly Mock<ITrenutniKorisnik> _korisnik = new();

    private const int VlasnikId = 4;
    private const int ProjektId = 11;

    private static readonly IReadOnlyList<VjestinaStavka> Katalog =
        [new VjestinaStavka(1, "C#"), new VjestinaStavka(2, "React")];

    private OglasiController Kontroler(int? prijavljeniId = VlasnikId)
    {
        _korisnik.SetupGet(k => k.Id).Returns(prijavljeniId);
        _vjestine.Setup(v => v.SveAsync()).ReturnsAsync(Katalog);

        return new OglasiController(_citanje.Object, _pisanje.Object, _vjestine.Object, _korisnik.Object)
            .SKontekstom();
    }

    private void VlasnikImaProjekt() =>
        _citanje.Setup(c => c.MojProjektAsync(ProjektId, VlasnikId))
                .ReturnsAsync(new Projekt { Id = ProjektId, Naziv = "Sustav za rezervaciju dvorana" });

    private void ProjektNijeNjegov() =>
        _citanje.Setup(c => c.MojProjektAsync(It.IsAny<int>(), It.IsAny<int>())).ReturnsAsync((Projekt?)null);

    private static NoviOglasViewModel Obrazac(string nazivUloge = "Frontend developer") => new()
    {
        ProjektId = ProjektId,
        NazivUloge = nazivUloge,
        Opis = "Rad na sucelju.",
        BrojMjesta = 2,
        VjestinaIds = [1]
    };

    private static void ProvjeriPreusmjeravanjeNaPrijavu(IActionResult rezultat)
    {
        var preusmjeravanje = Assert.IsType<RedirectToActionResult>(rezultat);

        Assert.Equal("Prijava", preusmjeravanje.ActionName);
        Assert.Equal("Racun", preusmjeravanje.ControllerName);
    }

    // ---------- popis oglasa projekta ----------

    [Fact]
    public async Task Projekt_bez_prijave_ne_dira_citanje()
    {
        var kontroler = Kontroler(prijavljeniId: null);

        var rezultat = await kontroler.Projekt(ProjektId);

        ProvjeriPreusmjeravanjeNaPrijavu(rezultat);
        _citanje.Verify(c => c.MojProjektAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Projekt_koji_nije_korisnikov_vraca_404()
    {
        var kontroler = Kontroler();
        ProjektNijeNjegov();

        var rezultat = await kontroler.Projekt(ProjektId);

        Assert.IsType<NotFoundResult>(rezultat);
        _citanje.Verify(c => c.ZaProjektAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Projekt_vlasnika_vraca_pogled_s_njegovim_oglasima()
    {
        var kontroler = Kontroler();
        VlasnikImaProjekt();
        IReadOnlyList<Oglas> oglasi = [new Oglas { Id = 1, NazivUloge = "Backend developer" }];
        _citanje.Setup(c => c.ZaProjektAsync(ProjektId)).ReturnsAsync(oglasi);

        var rezultat = await kontroler.Projekt(ProjektId);

        var pogled = Assert.IsType<ViewResult>(rezultat);
        Assert.Same(oglasi, pogled.Model);
        Assert.Equal("Sustav za rezervaciju dvorana",
            Assert.IsType<Projekt>(kontroler.ViewData["Projekt"]).Naziv);
    }

    // ---------- obrazac ----------

    [Fact]
    public async Task Novi_bez_prijave_ne_dira_citanje()
    {
        var kontroler = Kontroler(prijavljeniId: null);

        var rezultat = await kontroler.Novi(ProjektId);

        ProvjeriPreusmjeravanjeNaPrijavu(rezultat);
        _citanje.Verify(c => c.MojProjektAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Novi_za_projekt_koji_nije_korisnikov_vraca_404()
    {
        var kontroler = Kontroler();
        ProjektNijeNjegov();

        var rezultat = await kontroler.Novi(ProjektId);

        Assert.IsType<NotFoundResult>(rezultat);
        _vjestine.Verify(v => v.SveAsync(), Times.Never);
    }

    [Fact]
    public async Task Novi_vlasniku_vraca_obrazac_s_katalogom_vjestina()
    {
        var kontroler = Kontroler();
        VlasnikImaProjekt();

        var rezultat = await kontroler.Novi(ProjektId);

        var model = Assert.IsType<NoviOglasViewModel>(Assert.IsType<ViewResult>(rezultat).Model);
        Assert.Equal(ProjektId, model.ProjektId);
        Assert.Equal("Sustav za rezervaciju dvorana", model.ProjektNaziv);
        Assert.Equal(Katalog, model.SveVjestine);
    }

    // ---------- objava ----------

    [Fact]
    public async Task Novi_post_bez_prijave_ne_dira_servis()
    {
        var kontroler = Kontroler(prijavljeniId: null);

        var rezultat = await kontroler.Novi(Obrazac());

        ProvjeriPreusmjeravanjeNaPrijavu(rezultat);
        _pisanje.Verify(p => p.ObjaviAsync(It.IsAny<NoviOglas>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Novi_post_s_neispravnim_obrascem_ne_dira_servis_i_vraca_katalog()
    {
        var kontroler = Kontroler();
        kontroler.ModelState.AddModelError(nameof(NoviOglasViewModel.NazivUloge), "Naziv uloge ne smije biti prazan.");

        var rezultat = await kontroler.Novi(Obrazac(nazivUloge: ""));

        var model = Assert.IsType<NoviOglasViewModel>(Assert.IsType<ViewResult>(rezultat).Model);
        // popis vjestina ne dolazi s klijenta, pa bi obrazac bez ovoga bio prazan
        Assert.Equal(Katalog, model.SveVjestine);
        _pisanje.Verify(p => p.ObjaviAsync(It.IsAny<NoviOglas>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Novi_post_prosljeduje_servisu_podatke_obrasca_i_id_vlasnika()
    {
        var kontroler = Kontroler();
        _pisanje.Setup(p => p.ObjaviAsync(It.IsAny<NoviOglas>(), It.IsAny<int>())).ReturnsAsync(RezultatOglasa.Ok(9));

        await kontroler.Novi(Obrazac());

        _pisanje.Verify(p => p.ObjaviAsync(
            It.Is<NoviOglas>(o => o.ProjektId == ProjektId
                                  && o.NazivUloge == "Frontend developer"
                                  && o.BrojMjesta == 2
                                  && o.VjestinaIds.Count == 1),
            VlasnikId), Times.Once);
    }

    [Fact]
    public async Task Novi_post_kad_servis_uspije_vraca_na_popis_oglasa()
    {
        var kontroler = Kontroler();
        _pisanje.Setup(p => p.ObjaviAsync(It.IsAny<NoviOglas>(), VlasnikId)).ReturnsAsync(RezultatOglasa.Ok(9));

        var rezultat = await kontroler.Novi(Obrazac());

        var preusmjeravanje = Assert.IsType<RedirectToActionResult>(rezultat);
        Assert.Equal("Projekt", preusmjeravanje.ActionName);
        Assert.Equal(ProjektId, preusmjeravanje.RouteValues!["projektId"]);
        Assert.Equal("Oglas je objavljen.", kontroler.Poruka());
    }

    [Fact]
    public async Task Novi_post_kad_pravilo_odbije_stavlja_gresku_na_polje_koje_je_servis_naveo()
    {
        var kontroler = Kontroler();
        _pisanje.Setup(p => p.ObjaviAsync(It.IsAny<NoviOglas>(), VlasnikId))
                .ReturnsAsync(RezultatOglasa.Problem("VjestinaIds", "Odaberi barem jednu traženu vještinu."));

        var rezultat = await kontroler.Novi(Obrazac());

        var model = Assert.IsType<NoviOglasViewModel>(Assert.IsType<ViewResult>(rezultat).Model);
        Assert.Equal(Katalog, model.SveVjestine);
        Assert.Contains("Odaberi barem jednu traženu vještinu.",
            kontroler.ModelState["VjestinaIds"]!.Errors.Select(g => g.ErrorMessage));
    }

    [Fact]
    public async Task Novi_post_kad_pravilo_nema_polje_stavlja_gresku_u_sazetak()
    {
        var kontroler = Kontroler();
        _pisanje.Setup(p => p.ObjaviAsync(It.IsAny<NoviOglas>(), VlasnikId))
                .ReturnsAsync(RezultatOglasa.Problem(string.Empty, "Nesto je poslo po zlu."));

        await kontroler.Novi(Obrazac());

        Assert.Contains("Nesto je poslo po zlu.",
            kontroler.ModelState[string.Empty]!.Errors.Select(g => g.ErrorMessage));
    }
}
