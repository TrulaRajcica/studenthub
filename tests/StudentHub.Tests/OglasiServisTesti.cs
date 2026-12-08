using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Oglasi;
using StudentHub.Web.Services.Oglasi.Pravila;
using StudentHub.Web.Services.Vjestine;

namespace StudentHub.Tests;

/// <summary>
/// TIM4-52: objava oglasa za suradnika.
/// Kriteriji prihvacanja: oglas sadrzi opis uloge, trazene vjestine iz zajednicke liste i broj
/// mjesta; broj slobodnih mjesta inicijalno je jednak broju mjesta; oglas moze objaviti samo
/// vlasnik objavljenog projekta.
/// </summary>
public class OglasiServisTesti
{
    /// <summary>Servis s punim skupom pravila, istim kao u Program.cs.</summary>
    private static IOglasiPisanje Pisanje(TestBaza b)
    {
        var katalog = new KatalogVjestinaServis(b.Db);
        return new OglasiPisanjeServis(b.Db, new IPraviloOglasa[]
        {
            new NazivUlogeJeObavezan(),
            new OpisUlogeJeObavezan(),
            new BrojMjestaJeRazuman(),
            new BaremJednaTrazenaVjestina(),
            new TrazeneVjestineMorajuPostojati(katalog),
            new SamoVlasnikObjavljenogProjekta()
        });
    }

    private static async Task<Vjestina[]> VjestineAsync(TestBaza b, params string[] nazivi)
    {
        var vjestine = nazivi.Select(n => new Vjestina { Naziv = n }).ToArray();
        b.Db.Vjestine.AddRange(vjestine);
        await b.Db.SaveChangesAsync();
        return vjestine;
    }

    // --- uspjesna objava ---

    [Fact]
    public async Task Objava_VlasnikObjavljenogProjekta_Prolazi()
    {
        using var b = new TestBaza();
        var v = await VjestineAsync(b, "Backend", "Frontend");

        var rezultat = await Pisanje(b).ObjaviAsync(
            new NoviOglas(b.Projekt.Id, "  Frontend developer  ", "  Radis na suceljuu.  ", 3,
                          new[] { v[1].Id }), b.Ana.Id);

        Assert.True(rezultat.Uspjeh);
        Assert.NotNull(rezultat.OglasId);

        var oglas = await b.Db.Oglasi.AsNoTracking()
            .Include(o => o.TrazeneVjestine)
            .SingleAsync();

        Assert.Equal(b.Projekt.Id, oglas.ProjektId);
        Assert.Equal("Frontend developer", oglas.NazivUloge);   // razmaci se obrezuju
        Assert.Equal("Radis na suceljuu.", oglas.Opis);
        Assert.Equal(3, oglas.BrojMjesta);
        Assert.Equal(StatusOglasa.Otvoren, oglas.Status);
        Assert.Single(oglas.TrazeneVjestine);
        Assert.Equal(v[1].Id, oglas.TrazeneVjestine.Single().VjestinaId);
    }

    [Fact]
    public async Task Objava_SlobodnaMjestaSuJednakaBrojuMjesta()
    {
        using var b = new TestBaza();
        var v = await VjestineAsync(b, "Backend");

        await Pisanje(b).ObjaviAsync(
            new NoviOglas(b.Projekt.Id, "Backend developer", "Opis uloge.", 4, new[] { v[0].Id }), b.Ana.Id);

        var oglas = await b.Db.Oglasi.AsNoTracking().SingleAsync();
        Assert.Equal(4, oglas.BrojMjesta);
        Assert.Equal(4, oglas.BrojSlobodnihMjesta);
    }

    [Fact]
    public async Task Objava_PonovljenaVjestina_SpremaSeJednom()
    {
        using var b = new TestBaza();
        var v = await VjestineAsync(b, "Backend", "Frontend");

        await Pisanje(b).ObjaviAsync(
            new NoviOglas(b.Projekt.Id, "Uloga", "Opis uloge.", 1,
                          new[] { v[0].Id, v[0].Id, v[1].Id }), b.Ana.Id);

        var oglas = await b.Db.Oglasi.AsNoTracking().Include(o => o.TrazeneVjestine).SingleAsync();
        Assert.Equal(2, oglas.TrazeneVjestine.Count);
    }

    // --- tko smije objaviti (kriterij prihvacanja) ---

    [Fact]
    public async Task Objava_KorisnikKojiNijeVlasnik_Odbijena()
    {
        using var b = new TestBaza();
        var v = await VjestineAsync(b, "Backend");

        var rezultat = await Pisanje(b).ObjaviAsync(
            new NoviOglas(b.Projekt.Id, "Uloga", "Opis uloge.", 1, new[] { v[0].Id }), b.Ivan.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Oglasi);
    }

    [Fact]
    public async Task Objava_NaNeobjavljenProjekt_Odbijena()
    {
        using var b = new TestBaza();
        var v = await VjestineAsync(b, "Backend");

        var rezultat = await Pisanje(b).ObjaviAsync(
            new NoviOglas(b.Skica.Id, "Uloga", "Opis uloge.", 1, new[] { v[0].Id }), b.Ana.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Oglasi);
    }

    [Fact]
    public async Task Objava_NaObrisanProjekt_Odbijena()
    {
        using var b = new TestBaza();
        var v = await VjestineAsync(b, "Backend");

        var rezultat = await Pisanje(b).ObjaviAsync(
            new NoviOglas(b.Obrisan.Id, "Uloga", "Opis uloge.", 1, new[] { v[0].Id }), b.Ana.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Oglasi);
    }

    // --- sadrzaj oglasa ---

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Objava_PrazanNazivUloge_Odbijena(string naziv)
    {
        using var b = new TestBaza();
        var v = await VjestineAsync(b, "Backend");

        var rezultat = await Pisanje(b).ObjaviAsync(
            new NoviOglas(b.Projekt.Id, naziv, "Opis uloge.", 1, new[] { v[0].Id }), b.Ana.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("NazivUloge", rezultat.Polje);
        Assert.Empty(b.Db.Oglasi);
    }

    [Fact]
    public async Task Objava_PrazanOpis_Odbijena()
    {
        using var b = new TestBaza();
        var v = await VjestineAsync(b, "Backend");

        var rezultat = await Pisanje(b).ObjaviAsync(
            new NoviOglas(b.Projekt.Id, "Uloga", "   ", 1, new[] { v[0].Id }), b.Ana.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Opis", rezultat.Polje);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(21)]
    public async Task Objava_NevaljanBrojMjesta_Odbijena(int broj)
    {
        using var b = new TestBaza();
        var v = await VjestineAsync(b, "Backend");

        var rezultat = await Pisanje(b).ObjaviAsync(
            new NoviOglas(b.Projekt.Id, "Uloga", "Opis uloge.", broj, new[] { v[0].Id }), b.Ana.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("BrojMjesta", rezultat.Polje);
    }

    // --- vjestine iz zajednicke liste ---

    [Fact]
    public async Task Objava_BezIjedneVjestine_Odbijena()
    {
        using var b = new TestBaza();
        await VjestineAsync(b, "Backend");

        var rezultat = await Pisanje(b).ObjaviAsync(
            new NoviOglas(b.Projekt.Id, "Uloga", "Opis uloge.", 1, Array.Empty<int>()), b.Ana.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("VjestinaIds", rezultat.Polje);
    }

    [Fact]
    public async Task Objava_VjestinaKojeNemaUListi_Odbijena()
    {
        using var b = new TestBaza();
        await VjestineAsync(b, "Backend");

        var rezultat = await Pisanje(b).ObjaviAsync(
            new NoviOglas(b.Projekt.Id, "Uloga", "Opis uloge.", 1, new[] { 9999 }), b.Ana.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("VjestinaIds", rezultat.Polje);
        Assert.Empty(b.Db.Oglasi);
    }

    // --- citanje ---

    [Fact]
    public async Task Citanje_VracaOglaseProjektaNajnovijiPrvi()
    {
        using var b = new TestBaza();
        var v = await VjestineAsync(b, "Backend");
        var pisanje = Pisanje(b);

        await pisanje.ObjaviAsync(new NoviOglas(b.Projekt.Id, "Stariji", "Opis.", 1, new[] { v[0].Id }), b.Ana.Id);
        await pisanje.ObjaviAsync(new NoviOglas(b.Projekt.Id, "Noviji", "Opis.", 1, new[] { v[0].Id }), b.Ana.Id);

        var oglasi = await new OglasiCitanjeServis(b.Db).ZaProjektAsync(b.Projekt.Id);

        Assert.Equal(2, oglasi.Count);
        Assert.Equal("Noviji", oglasi[0].NazivUloge);
        Assert.NotNull(oglasi[0].TrazeneVjestine.Single().Vjestina);   // vjestina je ucitana za prikaz
    }

    [Fact]
    public async Task Citanje_TudiProjekt_VracaNull()
    {
        using var b = new TestBaza();
        var citanje = new OglasiCitanjeServis(b.Db);

        Assert.NotNull(await citanje.MojProjektAsync(b.Projekt.Id, b.Ana.Id));
        Assert.Null(await citanje.MojProjektAsync(b.Projekt.Id, b.Ivan.Id));
        Assert.Null(await citanje.MojProjektAsync(b.Obrisan.Id, b.Ana.Id));
    }
}
