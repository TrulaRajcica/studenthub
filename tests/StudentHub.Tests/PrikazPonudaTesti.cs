using StudentHub.Web.Models;
using StudentHub.Web.Services.Suradnja.Ponude;

namespace StudentHub.Tests;

/// <summary>
/// TIM4-68: prikaz oglasa na stranici projekta i lista "Moje ponude".
/// Servis citanja nista ne mijenja (ISP), pa ovdje provjeravamo samo sto pogled dobiva.
/// </summary>
public class PrikazPonudaTesti
{
    private static IPonudeCitanje Citanje(TestBaza b) => new PonudeCitanjeServis(b.Db);

    [Fact]
    public async Task ZaProjekt_PrikazujeSamoOtvoreneOglase()
    {
        using var b = new TestBaza();
        var otvoren = b.DodajOglas();
        b.DodajOglas(status: StatusOglasa.Zatvoren);

        var vm = await Citanje(b).ZaProjektAsync(b.Projekt.Id, b.Ivan.Id);

        var stavka = Assert.Single(vm.Oglasi);
        Assert.Equal(otvoren.Id, stavka.Oglas.Id);
    }

    [Fact]
    public async Task ZaProjekt_TudiStudent_SmijePoslati()
    {
        using var b = new TestBaza();
        b.DodajOglas();

        var vm = await Citanje(b).ZaProjektAsync(b.Projekt.Id, b.Ivan.Id);

        Assert.True(vm.SmijePoslati(vm.Oglasi[0]));
        Assert.Null(vm.RazlogBezObrasca(vm.Oglasi[0]));
    }

    [Fact]
    public async Task ZaProjekt_Vlasnica_NeDobivaObrazac()
    {
        using var b = new TestBaza();
        b.DodajOglas();

        var vm = await Citanje(b).ZaProjektAsync(b.Projekt.Id, b.Ana.Id);

        Assert.True(vm.JeVlasnikProjekta);
        Assert.False(vm.SmijePoslati(vm.Oglasi[0]));
        Assert.NotNull(vm.RazlogBezObrasca(vm.Oglasi[0]));
    }

    [Fact]
    public async Task ZaProjekt_Neprijavljen_NeDobivaObrazac()
    {
        using var b = new TestBaza();
        b.DodajOglas();

        var vm = await Citanje(b).ZaProjektAsync(b.Projekt.Id, null);

        Assert.False(vm.KorisnikJePrijavljen);
        Assert.False(vm.SmijePoslati(vm.Oglasi[0]));
    }

    [Fact]
    public async Task ZaProjekt_ClanTima_NeDobivaObrazac()
    {
        using var b = new TestBaza();
        b.DodajOglas();
        b.DodajUTim(b.Ivan);

        var vm = await Citanje(b).ZaProjektAsync(b.Projekt.Id, b.Ivan.Id);

        Assert.True(vm.JeClanTima);
        Assert.False(vm.SmijePoslati(vm.Oglasi[0]));
    }

    [Fact]
    public async Task ZaProjekt_VecPoslanaPonuda_ZatvaraObrazac()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        b.DodajPonudu(oglas, b.Ivan);

        var vm = await Citanje(b).ZaProjektAsync(b.Projekt.Id, b.Ivan.Id);

        Assert.True(vm.Oglasi[0].VecPoslanaPonuda);
        Assert.False(vm.SmijePoslati(vm.Oglasi[0]));
    }

    [Fact]
    public async Task ZaProjekt_PovucenaPonuda_PonovnoOtvaraObrazac()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        b.DodajPonudu(oglas, b.Ivan, StatusPonude.Povucena);

        var vm = await Citanje(b).ZaProjektAsync(b.Projekt.Id, b.Ivan.Id);

        Assert.False(vm.Oglasi[0].VecPoslanaPonuda);
        Assert.True(vm.SmijePoslati(vm.Oglasi[0]));
    }

    [Fact]
    public async Task ZaProjekt_TudaPonudaNaIstomOglasu_NeZatvaraObrazac()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        b.DodajPonudu(oglas, b.Admin);

        var vm = await Citanje(b).ZaProjektAsync(b.Projekt.Id, b.Ivan.Id);

        Assert.False(vm.Oglasi[0].VecPoslanaPonuda);
        Assert.True(vm.SmijePoslati(vm.Oglasi[0]));
    }

    [Fact]
    public async Task ZaProjekt_NepostojeciProjekt_VracaPraznuSekciju()
    {
        using var b = new TestBaza();

        var vm = await Citanje(b).ZaProjektAsync(999, b.Ivan.Id);

        Assert.Empty(vm.Oglasi);
    }

    [Fact]
    public async Task MojePonude_VracaSamoVlastite_SPodacimaZaPrikaz()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        b.DodajPonudu(oglas, b.Ivan, poruka: "Ivanova poruka");
        b.DodajPonudu(oglas, b.Admin, poruka: "Adminova poruka");

        var moje = await Citanje(b).MojePonudeAsync(b.Ivan.Id);

        var redak = Assert.Single(moje);
        Assert.Equal(b.Projekt.Naziv, redak.NazivProjekta);
        Assert.Equal(oglas.NazivUloge, redak.NazivUloge);
        Assert.Equal("Ivanova poruka", redak.Poruka);
        Assert.True(redak.SmijePovuci);
    }

    [Fact]
    public async Task MojePonude_PovucenaSeViseNeMozePovuci()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        b.DodajPonudu(oglas, b.Ivan, StatusPonude.Povucena);

        var moje = await Citanje(b).MojePonudeAsync(b.Ivan.Id);

        Assert.False(Assert.Single(moje).SmijePovuci);
    }
}
