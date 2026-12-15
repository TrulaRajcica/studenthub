using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Projekti.Uredivanje;
using StudentHub.Web.Services.Projekti.Uredivanje.Obavijesti;
using StudentHub.Web.Services.Projekti.Uredivanje.Pravila;

namespace StudentHub.Tests;

/// <summary>
/// TIM4-55: izmjena opisa projekta i zamjena materijala.
/// Kriteriji prihvacanja: samo vlasnik ureduje opis, kategoriju i materijale svog projekta;
/// postojeci materijali mogu se zamijeniti ili obrisati; izmjene su odmah vidljive.
///
/// Uz kriterije, testovi pokrivaju i tri oblikovna obrasca modula 2:
/// Builder (IzmjenaProjekta), Facade (UredivanjeProjektaFasada) i Observer (pretplatnici).
/// </summary>
public class UredivanjeProjektaTesti
{
    /// <summary>Pretplatnik koji samo biljezi primljene dogadaje.</summary>
    private sealed class ZapisnikPromjena : IPretplatnikNaPromjenuProjekta
    {
        public List<PromjenaProjekta> Primljeno { get; } = new();

        public Task ObavijestiAsync(PromjenaProjekta promjena)
        {
            Primljeno.Add(promjena);
            return Task.CompletedTask;
        }
    }

    /// <summary>Pretplatnik koji krsi ugovor i baca iznimku.</summary>
    private sealed class PokvareniPretplatnik : IPretplatnikNaPromjenuProjekta
    {
        public Task ObavijestiAsync(PromjenaProjekta promjena) =>
            throw new InvalidOperationException("namjerna greska u nuspojavi");
    }

    /// <summary>Fasada s punim skupom pravila, istim kao u Program.cs.</summary>
    private static IUredivanjeProjekta Fasada(TestBaza b, params IPretplatnikNaPromjenuProjekta[] pretplatnici) =>
        new UredivanjeProjektaFasada(
            b.Db,
            new IPraviloIzmjeneProjekta[]
            {
                new KategorijaIzmjeneMoraPostojati(),
                new NoviNazivOstajeJedinstven()
            },
            pretplatnici,
            NullLogger<UredivanjeProjektaFasada>.Instance);

    private static IzmjenaProjekta Izmjena(TestBaza b, Projekt projekt, int vlasnikId,
                                           string? naziv = null, string? opis = null, int? kategorijaId = null) =>
        IzmjenaProjekta.Za(projekt.Id, vlasnikId)
                       .SNazivom(naziv ?? projekt.Naziv)
                       .SOpisom(opis ?? projekt.Opis)
                       .UKategoriji(kategorijaId ?? projekt.KategorijaId)
                       .Sagradi();

    // --- Builder ---

    [Fact]
    public void Graditelj_BezNaziva_Baca()
    {
        var graditelj = IzmjenaProjekta.Za(1, 1).SOpisom("Opis").UKategoriji(1);

        Assert.Throws<InvalidOperationException>(() => graditelj.Sagradi());
    }

    [Fact]
    public void Graditelj_BezKategorije_Baca()
    {
        var graditelj = IzmjenaProjekta.Za(1, 1).SNazivom("Naziv").SOpisom("Opis");

        Assert.Throws<InvalidOperationException>(() => graditelj.Sagradi());
    }

    [Fact]
    public void Graditelj_ObrezujeRazmakeIPamtiSveKorake()
    {
        var izmjena = IzmjenaProjekta.Za(7, 3)
                                     .SNazivom("  Novi naziv  ")
                                     .SOpisom("  Novi opis  ")
                                     .UKategoriji(5)
                                     .Sagradi();

        Assert.Equal(7, izmjena.ProjektId);
        Assert.Equal(3, izmjena.VlasnikId);
        Assert.Equal("Novi naziv", izmjena.Naziv);
        Assert.Equal("Novi opis", izmjena.Opis);
        Assert.Equal(5, izmjena.KategorijaId);
    }

    // --- vlasnistvo i pravila ---

    [Fact]
    public async Task Izmjena_Vlasnik_SpremaNoviOpis()
    {
        using var b = new TestBaza();

        var rezultat = await Fasada(b).PrimijeniAsync(Izmjena(b, b.Projekt, b.Ana.Id, opis: "Prepravljen opis"));

        Assert.True(rezultat.Uspjeh);

        var projekt = await b.Db.Projekti.AsNoTracking().SingleAsync(p => p.Id == b.Projekt.Id);
        Assert.Equal("Prepravljen opis", projekt.Opis);
    }

    [Fact]
    public async Task Izmjena_TudiProjekt_NeMijenjaNista()
    {
        using var b = new TestBaza();
        var staro = b.Projekt.Opis;

        var rezultat = await Fasada(b).PrimijeniAsync(Izmjena(b, b.Projekt, b.Ivan.Id, opis: "Pokusaj"));

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Projekt", rezultat.Polje);

        var projekt = await b.Db.Projekti.AsNoTracking().SingleAsync(p => p.Id == b.Projekt.Id);
        Assert.Equal(staro, projekt.Opis);
    }

    [Fact]
    public async Task Izmjena_ObrisanProjekt_NijeDostupna()
    {
        using var b = new TestBaza();

        var rezultat = await Fasada(b).PrimijeniAsync(Izmjena(b, b.Obrisan, b.Ana.Id, opis: "Pokusaj"));

        Assert.False(rezultat.Uspjeh);
    }

    [Fact]
    public async Task Izmjena_NazivKojiVecKoristiDrugiMojProjekt_VracaGresku()
    {
        using var b = new TestBaza();

        var rezultat = await Fasada(b).PrimijeniAsync(Izmjena(b, b.Projekt, b.Ana.Id, naziv: b.Skica.Naziv));

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Naziv", rezultat.Polje);
    }

    [Fact]
    public async Task Izmjena_ZadrzavanjeVlastitogNaziva_Prolazi()
    {
        using var b = new TestBaza();

        // pravilo jedinstvenosti mora izuzeti projekt koji se mijenja
        var rezultat = await Fasada(b).PrimijeniAsync(Izmjena(b, b.Projekt, b.Ana.Id, opis: "Samo opis je nov"));

        Assert.True(rezultat.Uspjeh);
    }

    [Fact]
    public async Task Izmjena_NepostojecaKategorija_VracaGresku()
    {
        using var b = new TestBaza();

        var rezultat = await Fasada(b).PrimijeniAsync(Izmjena(b, b.Projekt, b.Ana.Id, kategorijaId: 999));

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("KategorijaId", rezultat.Polje);
    }

    // --- Observer ---

    [Fact]
    public async Task Izmjena_ObavjestavaSvePretplatnike_SPopisomPromijenjenihPolja()
    {
        using var b = new TestBaza();
        var prvi = new ZapisnikPromjena();
        var drugi = new ZapisnikPromjena();

        await Fasada(b, prvi, drugi).PrimijeniAsync(
            Izmjena(b, b.Projekt, b.Ana.Id, naziv: "Posve nov naziv", opis: "Nov opis"));

        foreach (var zapisnik in new[] { prvi, drugi })
        {
            var dogadaj = Assert.Single(zapisnik.Primljeno);
            Assert.Equal(b.Projekt.Id, dogadaj.ProjektId);
            Assert.Equal(b.Ana.Id, dogadaj.VlasnikId);
            Assert.Equal(new[] { "naziv", "opis" }, dogadaj.PromijenjenaPolja);
        }
    }

    [Fact]
    public async Task Izmjena_BezStvarnePromjene_NeObjavljujeDogadaj()
    {
        using var b = new TestBaza();
        var zapisnik = new ZapisnikPromjena();

        var rezultat = await Fasada(b, zapisnik).PrimijeniAsync(Izmjena(b, b.Projekt, b.Ana.Id));

        Assert.True(rezultat.Uspjeh);
        Assert.Empty(zapisnik.Primljeno);
    }

    [Fact]
    public async Task Izmjena_PretplatnikKojiBaca_NeRusiSpremanje()
    {
        using var b = new TestBaza();
        var zdravi = new ZapisnikPromjena();

        var rezultat = await Fasada(b, new PokvareniPretplatnik(), zdravi)
            .PrimijeniAsync(Izmjena(b, b.Projekt, b.Ana.Id, opis: "Nov opis"));

        Assert.True(rezultat.Uspjeh);
        Assert.Single(zdravi.Primljeno);   // pokvareni ne smije zaustaviti ostale

        var projekt = await b.Db.Projekti.AsNoTracking().SingleAsync(p => p.Id == b.Projekt.Id);
        Assert.Equal("Nov opis", projekt.Opis);
    }

    [Fact]
    public async Task OsvjeziDatumIzmjene_UpisujeDatumKojiSeVidiNaProjektu()
    {
        using var b = new TestBaza();
        Assert.Null(b.Projekt.DatumZadnjeIzmjene);

        await Fasada(b, new OsvjeziDatumIzmjene(b.Db))
            .PrimijeniAsync(Izmjena(b, b.Projekt, b.Ana.Id, opis: "Nov opis"));

        var projekt = await b.Db.Projekti.AsNoTracking().SingleAsync(p => p.Id == b.Projekt.Id);
        Assert.NotNull(projekt.DatumZadnjeIzmjene);
    }

    [Fact]
    public async Task Fasada_BezPravilaIPretplatnika_IDaljeSprema()
    {
        using var b = new TestBaza();

        // fasada ne ovisi o tome postoje li pravila i pretplatnici uopce
        var fasada = new UredivanjeProjektaFasada(
            b.Db,
            Array.Empty<IPraviloIzmjeneProjekta>(),
            Array.Empty<IPretplatnikNaPromjenuProjekta>(),
            NullLogger<UredivanjeProjektaFasada>.Instance);

        var rezultat = await fasada.PrimijeniAsync(Izmjena(b, b.Projekt, b.Ana.Id, opis: "Nov opis"));

        Assert.True(rezultat.Uspjeh);
    }

    // --- obrazac uredivanja ---

    [Fact]
    public async Task DohvatiZaUredivanje_SamoVlasnikDobivaProjekt()
    {
        using var b = new TestBaza();

        Assert.NotNull(await Fasada(b).DohvatiZaUredivanjeAsync(b.Projekt.Id, b.Ana.Id));
        Assert.Null(await Fasada(b).DohvatiZaUredivanjeAsync(b.Projekt.Id, b.Ivan.Id));
        Assert.Null(await Fasada(b).DohvatiZaUredivanjeAsync(b.Obrisan.Id, b.Ana.Id));
    }
}
