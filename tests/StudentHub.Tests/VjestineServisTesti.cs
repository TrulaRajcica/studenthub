using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Vjestine;

namespace StudentHub.Tests;

/// <summary>Odabir vjestina na profilu (TIM4-59, TIM4-72): spremanje u veznu tablicu i pravilo o preporukama.</summary>
public class VjestineServisTesti
{
    private static VjestineKorisnikaServis NoviServis(TestBaza b) =>
        new(b.Db, new IPraviloOdabiraVjestina[]
        {
            new SveVjestineMorajuPostojati(new KatalogVjestinaServis(b.Db))
        });

    private static async Task<Vjestina[]> DodajVjestineAsync(TestBaza b, params string[] nazivi)
    {
        var vjestine = nazivi.Select(n => new Vjestina { Naziv = n }).ToArray();
        b.Db.Vjestine.AddRange(vjestine);
        await b.Db.SaveChangesAsync();
        return vjestine;
    }

    private static async Task<List<int>> VjestineUBaziAsync(TestBaza b, int korisnikId) =>
        await b.Db.KorisnikVjestine.AsNoTracking()
            .Where(kv => kv.KorisnikId == korisnikId)
            .Select(kv => kv.VjestinaId)
            .OrderBy(id => id)
            .ToListAsync();

    // --- spremanje ---

    [Fact]
    public async Task Spremi_DodajeOdabraneVjestine()
    {
        using var b = new TestBaza();
        var v = await DodajVjestineAsync(b, "Backend", "Frontend", "DevOps");
        var servis = NoviServis(b);

        var rezultat = await servis.SpremiAsync(b.Ana.Id, new[] { v[0].Id, v[2].Id });

        Assert.True(rezultat.Uspjeh);
        Assert.Equal(new[] { v[0].Id, v[2].Id }, await VjestineUBaziAsync(b, b.Ana.Id));
    }

    [Fact]
    public async Task Spremi_ZamjenjujeSkup_NoveDodajeIzostavljeneUklanja()
    {
        using var b = new TestBaza();
        var v = await DodajVjestineAsync(b, "A", "B", "C");
        var servis = NoviServis(b);
        await servis.SpremiAsync(b.Ana.Id, new[] { v[0].Id, v[1].Id });

        var rezultat = await servis.SpremiAsync(b.Ana.Id, new[] { v[1].Id, v[2].Id });

        Assert.True(rezultat.Uspjeh);
        Assert.Equal(new[] { v[1].Id, v[2].Id }, await VjestineUBaziAsync(b, b.Ana.Id));
    }

    [Fact]
    public async Task Spremi_PrazanSkupUklanjaSve()
    {
        using var b = new TestBaza();
        var v = await DodajVjestineAsync(b, "A", "B");
        var servis = NoviServis(b);
        await servis.SpremiAsync(b.Ana.Id, new[] { v[0].Id, v[1].Id });

        var rezultat = await servis.SpremiAsync(b.Ana.Id, Array.Empty<int>());

        Assert.True(rezultat.Uspjeh);
        Assert.Empty(await VjestineUBaziAsync(b, b.Ana.Id));
    }

    [Fact]
    public async Task Spremi_DuplikatiIzZahtjevaSePretvaraljuUJedanRed()
    {
        using var b = new TestBaza();
        var v = await DodajVjestineAsync(b, "A");
        var servis = NoviServis(b);

        var rezultat = await servis.SpremiAsync(b.Ana.Id, new[] { v[0].Id, v[0].Id, v[0].Id });

        Assert.True(rezultat.Uspjeh);
        Assert.Single(await VjestineUBaziAsync(b, b.Ana.Id));
    }

    [Fact]
    public async Task Spremi_NepostojecaVjestinaOdbijaCijeliOdabirINistaSeNeMijenja()
    {
        using var b = new TestBaza();
        var v = await DodajVjestineAsync(b, "A", "B");
        var servis = NoviServis(b);
        await servis.SpremiAsync(b.Ana.Id, new[] { v[0].Id });

        var rezultat = await servis.SpremiAsync(b.Ana.Id, new[] { v[1].Id, 9999 });

        Assert.False(rezultat.Uspjeh);
        Assert.NotNull(rezultat.Greska);
        Assert.Equal(new[] { v[0].Id }, await VjestineUBaziAsync(b, b.Ana.Id));   // staro stanje netaknuto
    }

    [Fact]
    public async Task Spremi_NeDiraVjestineDrugogKorisnika()
    {
        using var b = new TestBaza();
        var v = await DodajVjestineAsync(b, "A", "B");
        var servis = NoviServis(b);
        await servis.SpremiAsync(b.Ivan.Id, new[] { v[0].Id });

        await servis.SpremiAsync(b.Ana.Id, new[] { v[1].Id });
        await servis.SpremiAsync(b.Ana.Id, Array.Empty<int>());

        Assert.Equal(new[] { v[0].Id }, await VjestineUBaziAsync(b, b.Ivan.Id));
    }

    [Fact]
    public async Task Spremi_NepostojeciKorisnikJeProblem()
    {
        using var b = new TestBaza();
        var v = await DodajVjestineAsync(b, "A");
        var servis = NoviServis(b);

        var rezultat = await servis.SpremiAsync(9999, new[] { v[0].Id });

        Assert.False(rezultat.Uspjeh);
    }

    // --- citanje i pravilo o preporukama ---

    [Fact]
    public async Task Dohvati_VracaOdabraneAbecednimRedom()
    {
        using var b = new TestBaza();
        var v = await DodajVjestineAsync(b, "Testiranje", "Backend", "DevOps");
        var servis = NoviServis(b);
        await servis.SpremiAsync(b.Ana.Id, new[] { v[0].Id, v[1].Id, v[2].Id });

        var sazetak = await servis.DohvatiAsync(b.Ana.Id);

        Assert.Equal(new[] { "Backend", "DevOps", "Testiranje" }, sazetak.Odabrane.Select(x => x.Naziv));
    }

    [Fact]
    public async Task Preporuke_ProfilBezVjestinaNeUlaziUPreporuke()
    {
        using var b = new TestBaza();
        var v = await DodajVjestineAsync(b, "A");
        var servis = NoviServis(b);

        Assert.False((await servis.DohvatiAsync(b.Ana.Id)).UlaziUPreporuke);

        await servis.SpremiAsync(b.Ana.Id, new[] { v[0].Id });
        Assert.True((await servis.DohvatiAsync(b.Ana.Id)).UlaziUPreporuke);

        await servis.SpremiAsync(b.Ana.Id, Array.Empty<int>());
        Assert.False((await servis.DohvatiAsync(b.Ana.Id)).UlaziUPreporuke);
    }

    // --- zajednicka lista ---

    [Fact]
    public async Task Katalog_VracaSveVjestineAbecednimRedom()
    {
        using var b = new TestBaza();
        await DodajVjestineAsync(b, "Sigurnost", "Backend", "Frontend");

        var sve = await new KatalogVjestinaServis(b.Db).SveAsync();

        Assert.Equal(new[] { "Backend", "Frontend", "Sigurnost" }, sve.Select(x => x.Naziv));
    }

    // --- pravilo samo za sebe (OCP: svako pravilo se testira odvojeno od servisa) ---

    [Fact]
    public async Task Pravilo_PrihvacaPoznateIOdbijaNepoznate()
    {
        using var b = new TestBaza();
        var v = await DodajVjestineAsync(b, "A");
        var pravilo = new SveVjestineMorajuPostojati(new KatalogVjestinaServis(b.Db));

        Assert.Null(await pravilo.ProvjeriAsync(new OdabirVjestina(b.Ana.Id, new HashSet<int> { v[0].Id })));
        Assert.Null(await pravilo.ProvjeriAsync(new OdabirVjestina(b.Ana.Id, new HashSet<int>())));
        Assert.NotNull(await pravilo.ProvjeriAsync(new OdabirVjestina(b.Ana.Id, new HashSet<int> { v[0].Id, 9999 })));
    }
}
