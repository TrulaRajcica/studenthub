using Microsoft.AspNetCore.Mvc;
using Moq;
using StudentHub.Web.Controllers;
using StudentHub.Web.Models;
using StudentHub.Web.Models.ViewModels;
using StudentHub.Web.Services;
using StudentHub.Web.Services.Feedback;

namespace StudentHub.Tests;

/// <summary>
/// Jedinicni testovi FeedbackControllera (TIM4-206, modul 3).
///
/// Svi slojevi ispod kontrolera su dvojnici (Moq): citanje, pisanje, odgovori i podatak
/// o prijavljenom korisniku. Nema baze, nema pravila, nema Razora - provjerava se samo
/// ono za sto kontroler odgovara: koga pita, kada ga uopce ne pita i kamo vraca korisnika.
///
/// Zato se dio testova vrti oko Verify(..., Times.Never): da neprijavljen korisnik ili
/// neispravan obrazac uopce ne dodu do servisnog sloja.
/// </summary>
public class FeedbackKontrolerTesti
{
    private readonly Mock<IFeedbackCitanje> _citanje = new();
    private readonly Mock<IFeedbackPisanje> _pisanje = new();
    private readonly Mock<IOdgovoriPisanje> _odgovori = new();
    private readonly Mock<ITrenutniKorisnik> _korisnik = new();

    private const int AutorId = 7;

    private FeedbackController Kontroler(int? prijavljeniId = AutorId)
    {
        _korisnik.SetupGet(k => k.Id).Returns(prijavljeniId);

        return new FeedbackController(_citanje.Object, _pisanje.Object, _odgovori.Object, _korisnik.Object)
            .SKontekstom();
    }

    private static UnosFeedbackaVm Unos(string komentar = "Dobar projekt.", int ocjena = 4) =>
        new() { ProjektId = 3, Komentar = komentar, Ocjena = ocjena };

    private static void ProvjeriPreusmjeravanjeNaPrijavu(IActionResult rezultat)
    {
        var preusmjeravanje = Assert.IsType<RedirectToActionResult>(rezultat);

        Assert.Equal("Prijava", preusmjeravanje.ActionName);
        Assert.Equal("Racun", preusmjeravanje.ControllerName);
    }

    private static RedirectToActionResult ProvjeriPovratakNaDetalje(IActionResult rezultat, int projektId)
    {
        var preusmjeravanje = Assert.IsType<RedirectToActionResult>(rezultat);

        Assert.Equal("Detalji", preusmjeravanje.ActionName);
        Assert.Equal("Projekti", preusmjeravanje.ControllerName);
        Assert.Equal(projektId, preusmjeravanje.RouteValues!["id"]);

        return preusmjeravanje;
    }

    // ---------- objava ----------

    [Fact]
    public async Task Objavi_bez_prijave_ne_dira_servis()
    {
        var kontroler = Kontroler(prijavljeniId: null);

        var rezultat = await kontroler.Objavi(Unos());

        ProvjeriPreusmjeravanjeNaPrijavu(rezultat);
        _pisanje.Verify(p => p.ObjaviAsync(It.IsAny<NoviFeedback>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Objavi_s_neispravnim_obrascem_ne_dira_servis()
    {
        var kontroler = Kontroler();
        kontroler.ModelState.AddModelError(nameof(UnosFeedbackaVm.Komentar), "Komentar ne smije biti prazan.");

        var rezultat = await kontroler.Objavi(Unos(komentar: ""));

        ProvjeriPovratakNaDetalje(rezultat, 3);
        Assert.Equal("Komentar ne smije biti prazan.", kontroler.Greska());
        _pisanje.Verify(p => p.ObjaviAsync(It.IsAny<NoviFeedback>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Objavi_prosljeduje_servisu_podatke_obrasca_i_id_autora()
    {
        var kontroler = Kontroler();
        _pisanje.Setup(p => p.ObjaviAsync(It.IsAny<NoviFeedback>(), It.IsAny<int>()))
                .ReturnsAsync(RezultatFeedbacka.Ok);

        await kontroler.Objavi(Unos("Jasna dokumentacija.", 5));

        _pisanje.Verify(p => p.ObjaviAsync(
            It.Is<NoviFeedback>(f => f.ProjektId == 3 && f.Komentar == "Jasna dokumentacija." && f.Ocjena == 5),
            AutorId), Times.Once);
    }

    [Fact]
    public async Task Objavi_kad_servis_uspije_javlja_poruku()
    {
        var kontroler = Kontroler();
        _pisanje.Setup(p => p.ObjaviAsync(It.IsAny<NoviFeedback>(), AutorId))
                .ReturnsAsync(RezultatFeedbacka.Ok);

        var rezultat = await kontroler.Objavi(Unos());

        ProvjeriPovratakNaDetalje(rezultat, 3);
        Assert.Equal("Komentar je objavljen.", kontroler.Poruka());
        Assert.Null(kontroler.Greska());
    }

    [Fact]
    public async Task Objavi_kad_servis_odbije_javlja_gresku_servisa()
    {
        var kontroler = Kontroler();
        _pisanje.Setup(p => p.ObjaviAsync(It.IsAny<NoviFeedback>(), AutorId))
                .ReturnsAsync(RezultatFeedbacka.Problem("Ovaj projekt si već ocijenio."));

        var rezultat = await kontroler.Objavi(Unos());

        ProvjeriPovratakNaDetalje(rezultat, 3);
        Assert.Equal("Ovaj projekt si već ocijenio.", kontroler.Greska());
        Assert.Null(kontroler.Poruka());
    }

    // ---------- uredivanje ----------

    [Fact]
    public async Task Uredi_bez_prijave_ne_dira_citanje()
    {
        var kontroler = Kontroler(prijavljeniId: null);

        var rezultat = await kontroler.Uredi(12);

        ProvjeriPreusmjeravanjeNaPrijavu(rezultat);
        _citanje.Verify(c => c.DohvatiVlastitiAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Uredi_kad_komentar_nije_autorov_vraca_404()
    {
        var kontroler = Kontroler();
        _citanje.Setup(c => c.DohvatiVlastitiAsync(12, AutorId)).ReturnsAsync((Feedback?)null);

        var rezultat = await kontroler.Uredi(12);

        Assert.IsType<NotFoundResult>(rezultat);
    }

    [Fact]
    public async Task Uredi_vlastiti_komentar_puni_obrazac_postojecim_vrijednostima()
    {
        var kontroler = Kontroler();
        _citanje.Setup(c => c.DohvatiVlastitiAsync(12, AutorId)).ReturnsAsync(new Feedback
        {
            Id = 12,
            ProjektId = 3,
            Komentar = "Prvi dojam.",
            Ocjena = 3,
            Projekt = new Projekt { Id = 3, Naziv = "Generator rasporeda" }
        });

        var rezultat = await kontroler.Uredi(12);

        var model = Assert.IsType<IzmjenaFeedbackaVm>(Assert.IsType<ViewResult>(rezultat).Model);
        Assert.Equal(12, model.FeedbackId);
        Assert.Equal(3, model.ProjektId);
        Assert.Equal("Generator rasporeda", model.ProjektNaziv);
        Assert.Equal("Prvi dojam.", model.Komentar);
        Assert.Equal(3, model.Ocjena);
    }

    [Fact]
    public async Task Uredi_s_neispravnim_obrascem_ne_dira_servis()
    {
        var kontroler = Kontroler();
        kontroler.ModelState.AddModelError(nameof(IzmjenaFeedbackaVm.Ocjena), "Ocjena mora biti od 1 do 5.");
        var izmjena = new IzmjenaFeedbackaVm { FeedbackId = 12, ProjektId = 3, Komentar = "Tekst.", Ocjena = 9 };

        var rezultat = await kontroler.Uredi(izmjena);

        Assert.Same(izmjena, Assert.IsType<ViewResult>(rezultat).Model);
        _pisanje.Verify(p => p.IzmijeniAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int>()),
                        Times.Never);
    }

    [Fact]
    public async Task Uredi_kad_servis_odbije_vraca_obrazac_s_greskom_u_ModelStateu()
    {
        var kontroler = Kontroler();
        _pisanje.Setup(p => p.IzmijeniAsync(12, AutorId, It.IsAny<string>(), It.IsAny<int>()))
                .ReturnsAsync(RezultatFeedbacka.Problem("Možeš uređivati samo vlastiti komentar."));

        var rezultat = await kontroler.Uredi(
            new IzmjenaFeedbackaVm { FeedbackId = 12, ProjektId = 3, Komentar = "Tekst.", Ocjena = 4 });

        Assert.IsType<ViewResult>(rezultat);
        Assert.False(kontroler.ModelState.IsValid);
        Assert.Contains("Možeš uređivati samo vlastiti komentar.",
            kontroler.ModelState[string.Empty]!.Errors.Select(g => g.ErrorMessage));
    }

    [Fact]
    public async Task Uredi_kad_servis_uspije_vraca_na_detalje_s_porukom()
    {
        var kontroler = Kontroler();
        _pisanje.Setup(p => p.IzmijeniAsync(12, AutorId, "Novi tekst.", 2)).ReturnsAsync(RezultatFeedbacka.Ok);

        var rezultat = await kontroler.Uredi(
            new IzmjenaFeedbackaVm { FeedbackId = 12, ProjektId = 3, Komentar = "Novi tekst.", Ocjena = 2 });

        ProvjeriPovratakNaDetalje(rezultat, 3);
        Assert.Equal("Komentar je izmijenjen.", kontroler.Poruka());
    }

    // ---------- brisanje ----------

    [Fact]
    public async Task Obrisi_bez_prijave_ne_dira_servis()
    {
        var kontroler = Kontroler(prijavljeniId: null);

        var rezultat = await kontroler.Obrisi(12, 3);

        ProvjeriPreusmjeravanjeNaPrijavu(rezultat);
        _pisanje.Verify(p => p.ObrisiAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Obrisi_kad_servis_uspije_javlja_poruku()
    {
        var kontroler = Kontroler();
        _pisanje.Setup(p => p.ObrisiAsync(12, AutorId)).ReturnsAsync(RezultatFeedbacka.Ok);

        var rezultat = await kontroler.Obrisi(12, 3);

        ProvjeriPovratakNaDetalje(rezultat, 3);
        Assert.Equal("Komentar je obrisan.", kontroler.Poruka());
    }

    [Fact]
    public async Task Obrisi_kad_servis_odbije_javlja_gresku()
    {
        var kontroler = Kontroler();
        _pisanje.Setup(p => p.ObrisiAsync(12, AutorId))
                .ReturnsAsync(RezultatFeedbacka.Problem("Komentar je već obrisan."));

        var rezultat = await kontroler.Obrisi(12, 3);

        ProvjeriPovratakNaDetalje(rezultat, 3);
        Assert.Equal("Komentar je već obrisan.", kontroler.Greska());
    }

    // ---------- odgovori ----------

    [Fact]
    public async Task Odgovori_s_neispravnim_obrascem_ne_dira_servis()
    {
        var kontroler = Kontroler();
        kontroler.ModelState.AddModelError(nameof(OdgovorVm.Tekst), "Odgovor ne smije biti prazan.");

        var rezultat = await kontroler.Odgovori(new OdgovorVm { FeedbackId = 12, ProjektId = 3, Tekst = "" });

        ProvjeriPovratakNaDetalje(rezultat, 3);
        Assert.Equal("Odgovor ne smije biti prazan.", kontroler.Greska());
        _odgovori.Verify(o => o.ObjaviAsync(It.IsAny<NoviOdgovor>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Odgovori_prosljeduje_servisu_komentar_i_tekst()
    {
        var kontroler = Kontroler();
        _odgovori.Setup(o => o.ObjaviAsync(It.IsAny<NoviOdgovor>(), AutorId)).ReturnsAsync(RezultatFeedbacka.Ok);

        var rezultat = await kontroler.Odgovori(
            new OdgovorVm { FeedbackId = 12, ProjektId = 3, Tekst = "Hvala na komentaru." });

        ProvjeriPovratakNaDetalje(rezultat, 3);
        Assert.Equal("Odgovor je objavljen.", kontroler.Poruka());
        _odgovori.Verify(o => o.ObjaviAsync(
            It.Is<NoviOdgovor>(n => n.FeedbackId == 12 && n.Tekst == "Hvala na komentaru."), AutorId), Times.Once);
    }

    [Fact]
    public async Task ObrisiOdgovor_bez_prijave_ne_dira_servis()
    {
        var kontroler = Kontroler(prijavljeniId: null);

        var rezultat = await kontroler.ObrisiOdgovor(5, 3);

        ProvjeriPreusmjeravanjeNaPrijavu(rezultat);
        _odgovori.Verify(o => o.ObrisiAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task ObrisiOdgovor_kad_servis_odbije_javlja_gresku()
    {
        var kontroler = Kontroler();
        _odgovori.Setup(o => o.ObrisiAsync(5, AutorId))
                 .ReturnsAsync(RezultatFeedbacka.Problem("Možeš obrisati samo vlastiti odgovor."));

        var rezultat = await kontroler.ObrisiOdgovor(5, 3);

        ProvjeriPovratakNaDetalje(rezultat, 3);
        Assert.Equal("Možeš obrisati samo vlastiti odgovor.", kontroler.Greska());
    }

    // ---------- stara ruta ----------

    [Fact]
    public void Projekt_preusmjerava_na_detalje_s_filtrom_ocjene()
    {
        var kontroler = Kontroler();

        var preusmjeravanje = Assert.IsType<RedirectToActionResult>(kontroler.Projekt(3, ocjena: 5));

        Assert.Equal("Detalji", preusmjeravanje.ActionName);
        Assert.Equal("Projekti", preusmjeravanje.ControllerName);
        Assert.Equal(3, preusmjeravanje.RouteValues!["id"]);
        Assert.Equal(5, preusmjeravanje.RouteValues["ocjena"]);
    }
}
