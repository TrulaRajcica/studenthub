using Moq;
using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Feedback;
using StudentHub.Web.Services.Feedback.Pravila;
using StudentHub.Web.Services.Oglasi;
using StudentHub.Web.Services.Oglasi.Pravila;
using StudentHub.Web.Services.Suradnja.Ponude;
using StudentHub.Web.Services.Suradnja.Ponude.Pravila;

namespace StudentHub.Tests;

/// <summary>
/// Jedinicni testovi servisa modula 3 s dvojnicima za pravila (TIM4-206).
///
/// Postojeci testovi servisa (OglasiServisTesti, FeedbackServisTesti, PonudeTesti) rade s
/// pravim pravilima i provjeravaju ISHOD. Ovdje su pravila mockovi, pa se provjerava
/// INTERAKCIJA: da servis ne zna koje pravilo sto provjerava, da staje na prvom koje
/// odbije, da tada nista ne sprema i da gresku vrati onakvu kakvu mu je pravilo dalo.
///
/// To je ono sto cuva OCP iz naseg dizajna: novo pravilo se doda u Program.cs, bez diranja
/// servisa. Baza je i dalje prava (SQLite u memoriji), jer je ona dio onoga sto servis radi -
/// po Meszarosu fake, ne mock.
/// </summary>
public class PisanjeSDublerimaTesti
{
    // ---------- oglasi ----------

    private static Mock<IPraviloOglasa> PraviloOglasa(string? greska, string polje = "")
    {
        var pravilo = new Mock<IPraviloOglasa>();

        pravilo.SetupGet(p => p.Polje).Returns(polje);
        pravilo.Setup(p => p.ProvjeriAsync(It.IsAny<NoviOglas>(), It.IsAny<int>(), It.IsAny<StudentHubDbContext>()))
               .ReturnsAsync(greska);

        return pravilo;
    }

    [Fact]
    public async Task ObjaviOglas_prosljeduje_pravilu_podatke_i_id_vlasnika()
    {
        using var baza = new TestBaza();
        var pravilo = PraviloOglasa(greska: null);
        var servis = new OglasiPisanjeServis(baza.Db, [pravilo.Object]);

        await servis.ObjaviAsync(
            new NoviOglas(baza.Projekt.Id, "Tester", "Pise testove.", 2, []), baza.Ana.Id);

        pravilo.Verify(p => p.ProvjeriAsync(
            It.Is<NoviOglas>(o => o.NazivUloge == "Tester" && o.BrojMjesta == 2),
            baza.Ana.Id,
            It.IsAny<StudentHubDbContext>()), Times.Once);
    }

    [Fact]
    public async Task ObjaviOglas_staje_na_prvom_pravilu_koje_odbije()
    {
        using var baza = new TestBaza();
        var prvo = PraviloOglasa("Prvo pravilo odbija.", polje: "NazivUloge");
        var drugo = PraviloOglasa(greska: null);
        var servis = new OglasiPisanjeServis(baza.Db, [prvo.Object, drugo.Object]);

        var rezultat = await servis.ObjaviAsync(
            new NoviOglas(baza.Projekt.Id, "Tester", "Pise testove.", 1, []), baza.Ana.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Prvo pravilo odbija.", rezultat.Greska);
        Assert.Equal("NazivUloge", rezultat.Polje);
        drugo.Verify(p => p.ProvjeriAsync(It.IsAny<NoviOglas>(), It.IsAny<int>(), It.IsAny<StudentHubDbContext>()),
                     Times.Never);
        Assert.Empty(baza.Db.Oglasi);
    }

    [Fact]
    public async Task ObjaviOglas_bez_ijednog_pravila_sprema_oglas()
    {
        using var baza = new TestBaza();
        var servis = new OglasiPisanjeServis(baza.Db, []);

        var rezultat = await servis.ObjaviAsync(
            new NoviOglas(baza.Projekt.Id, "Tester", "Pise testove.", 3, []), baza.Ana.Id);

        // servis ne zna ni jedno pravilo: bez njih prolazi i ono sto bi pravila odbila
        Assert.True(rezultat.Uspjeh);
        Assert.Equal(3, baza.Db.Oglasi.Single().BrojSlobodnihMjesta);
    }

    // ---------- feedback ----------

    private static Mock<IPraviloFeedbacka> PraviloFeedbacka(string? greska)
    {
        var pravilo = new Mock<IPraviloFeedbacka>();

        pravilo.Setup(p => p.ProvjeriAsync(It.IsAny<NoviFeedback>(), It.IsAny<int>(), It.IsAny<StudentHubDbContext>()))
               .ReturnsAsync(greska);

        return pravilo;
    }

    [Fact]
    public async Task ObjaviFeedback_staje_na_prvom_pravilu_koje_odbije_i_nista_ne_sprema()
    {
        using var baza = new TestBaza();
        var prvo = PraviloFeedbacka("Prvo pravilo odbija.");
        var drugo = PraviloFeedbacka(null);
        var servis = new FeedbackPisanjeServis(baza.Db, baza.Prosjek(),
                                               [prvo.Object, drugo.Object], []);

        var rezultat = await servis.ObjaviAsync(
            new NoviFeedback(baza.Projekt.Id, "Dobar projekt.", 5), baza.Ivan.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Prvo pravilo odbija.", rezultat.Greska);
        drugo.Verify(p => p.ProvjeriAsync(It.IsAny<NoviFeedback>(), It.IsAny<int>(), It.IsAny<StudentHubDbContext>()),
                     Times.Never);
        Assert.Empty(baza.Db.Feedbackovi);
    }

    [Fact]
    public async Task IzmijeniFeedback_kad_pravilo_izmjene_odbije_ne_dira_zapis()
    {
        using var baza = new TestBaza();
        baza.DodajFeedback(baza.Ivan, ocjena: 3, komentar: "Prvi dojam.");
        var feedbackId = await baza.ZadnjiFeedbackIdAsync();

        var pravilo = new Mock<IPraviloIzmjene>();
        pravilo.Setup(p => p.ProvjeriAsync(It.IsAny<Web.Models.Feedback>(), It.IsAny<int>(),
                                           It.IsAny<StudentHubDbContext>()))
               .ReturnsAsync("Pravilo izmjene odbija.");

        var servis = new FeedbackPisanjeServis(baza.Db, baza.Prosjek(), [], [pravilo.Object]);

        var rezultat = await servis.IzmijeniAsync(feedbackId, baza.Ivan.Id, "Izmijenjeno.", 1);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Pravilo izmjene odbija.", rezultat.Greska);
        Assert.Equal("Prvi dojam.", baza.Db.Feedbackovi.Single().Komentar);
    }

    // ---------- ponude: redoslijed koraka u template metodi ----------

    private static Mock<IPraviloSlanja> PraviloSlanja(string? greska)
    {
        var pravilo = new Mock<IPraviloSlanja>();

        pravilo.SetupGet(p => p.Polje).Returns("");
        pravilo.Setup(p => p.ProvjeriAsync(It.IsAny<Oglas>(), It.IsAny<int>(), It.IsAny<string>(),
                                           It.IsAny<StudentHubDbContext>()))
               .ReturnsAsync(greska);

        return pravilo;
    }

    [Fact]
    public async Task SlanjePonude_kad_pravilo_odbije_ne_sprema_i_ne_obavjestava()
    {
        using var baza = new TestBaza();
        var oglas = baza.DodajOglas();
        var obavjestavac = new SnimacObavijesti();
        var pravilo = PraviloSlanja("Pravilo odbija.");
        var slanje = new SlanjePonude(baza.Db, obavjestavac, [pravilo.Object]);

        var rezultat = await slanje.PosaljiAsync(oglas.Id, baza.Ivan.Id, "Javljam se.");

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Pravilo odbija.", rezultat.Greska);
        Assert.Empty(baza.Db.Ponude);
        Assert.Empty(obavjestavac.Poslano);
        Assert.Equal(0, obavjestavac.BrojStvorenihKanala);
    }

    [Fact]
    public async Task SlanjePonude_kad_pravila_produ_prvo_sprema_pa_obavjestava()
    {
        using var baza = new TestBaza();
        var oglas = baza.DodajOglas();
        var obavjestavac = new SnimacObavijesti();
        var pravilo = PraviloSlanja(greska: null);
        var slanje = new SlanjePonude(baza.Db, obavjestavac, [pravilo.Object]);

        var rezultat = await slanje.PosaljiAsync(oglas.Id, baza.Ivan.Id, "Javljam se.");

        Assert.True(rezultat.Uspjeh);
        pravilo.Verify(p => p.ProvjeriAsync(It.IsAny<Oglas>(), baza.Ivan.Id, "Javljam se.",
                                            It.IsAny<StudentHubDbContext>()), Times.Once);

        // kostur iz ObradaPonude: pravila -> spremanje -> obavijest. Obavijest nosi id
        // koji postoji u bazi, dakle poslana je tek nakon spremanja.
        var ponuda = baza.Db.Ponude.Single();
        Assert.Equal(rezultat.PonudaId, ponuda.Id);
        Assert.Equal(baza.Ana.Email, Assert.Single(obavjestavac.Poslano).PrimateljEmail);
    }
}
