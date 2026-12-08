using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Services.Profil;

namespace StudentHub.Tests;

/// <summary>Uredivanje profila i profilna slika (TIM4-6, TIM4-71).</summary>
public class ProfilServisTesti
{
    private static readonly byte[] PngPotpis = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>Dovoljno velik "PNG": ispravan potpis pa zapuna.</summary>
    private static MemoryStream ValjanPng(int ukupnoBajtova = 200)
    {
        var bajtovi = new byte[ukupnoBajtova];
        PngPotpis.CopyTo(bajtovi, 0);
        return new MemoryStream(bajtovi);
    }

    private static ProfilnaSlikaServis NoviServis(TestBaza b, LaznaPohrana pohrana) =>
        new(b.Db, pohrana, new IPraviloSlike[]
        {
            new DopusteniFormatiSlike(), new NajviseDvaMbSlike(), new SadrzajOdgovaraSlici()
        });

    // --- uredivanje podataka ---

    [Fact]
    public async Task Uredivanje_SpremaObrezanePodatke()
    {
        using var b = new TestBaza();
        var servis = new UredivanjeProfilaServis(b.Db);

        var rezultat = await servis.SpremiAsync(b.Ana.Id, new IzmjenaProfila("  Anamarija ", " Horvat ", "  Volim backend.  "));

        Assert.True(rezultat.Uspjeh);
        var k = await b.Db.Korisnici.AsNoTracking().SingleAsync(x => x.Id == b.Ana.Id);
        Assert.Equal("Anamarija", k.Ime);
        Assert.Equal("Horvat", k.Prezime);
        Assert.Equal("Volim backend.", k.Biografija);
    }

    [Fact]
    public async Task Uredivanje_PraznaBiografijaPostajeNull()
    {
        using var b = new TestBaza();
        var servis = new UredivanjeProfilaServis(b.Db);

        await servis.SpremiAsync(b.Ana.Id, new IzmjenaProfila("Ana", "Marić", "   "));

        var k = await b.Db.Korisnici.AsNoTracking().SingleAsync(x => x.Id == b.Ana.Id);
        Assert.Null(k.Biografija);
    }

    [Theory]
    [InlineData("", "Marić")]
    [InlineData("Ana", "   ")]
    public async Task Uredivanje_OdbijaPrazanImeIliPrezime(string ime, string prezime)
    {
        using var b = new TestBaza();
        var servis = new UredivanjeProfilaServis(b.Db);

        var rezultat = await servis.SpremiAsync(b.Ana.Id, new IzmjenaProfila(ime, prezime, null));

        Assert.False(rezultat.Uspjeh);
        var k = await b.Db.Korisnici.AsNoTracking().SingleAsync(x => x.Id == b.Ana.Id);
        Assert.Equal("Ana", k.Ime);   // nista nije promijenjeno
    }

    [Fact]
    public async Task Uredivanje_OdbijaPredugoIme()
    {
        using var b = new TestBaza();
        var servis = new UredivanjeProfilaServis(b.Db);

        var rezultat = await servis.SpremiAsync(b.Ana.Id,
            new IzmjenaProfila(new string('A', ProfilGranice.Ime + 1), "Marić", null));

        Assert.False(rezultat.Uspjeh);
    }

    [Fact]
    public async Task Uredivanje_NepostojeciKorisnikJeProblem()
    {
        using var b = new TestBaza();
        var servis = new UredivanjeProfilaServis(b.Db);

        var rezultat = await servis.SpremiAsync(9999, new IzmjenaProfila("Ana", "Marić", null));

        Assert.False(rezultat.Uspjeh);
    }

    [Fact]
    public async Task Uredivanje_NeDiraEmailIUlogu()
    {
        using var b = new TestBaza();
        var servis = new UredivanjeProfilaServis(b.Db);

        await servis.SpremiAsync(b.Ana.Id, new IzmjenaProfila("Novo", "Ime", null));

        var k = await b.Db.Korisnici.AsNoTracking().SingleAsync(x => x.Id == b.Ana.Id);
        Assert.Equal("ana@test.hr", k.Email);
        Assert.Equal(b.Ana.Uloga, k.Uloga);
    }

    // --- citanje ---

    [Fact]
    public async Task Citanje_VracaPodatkeIInicijale()
    {
        using var b = new TestBaza();
        var servis = new ProfilServis(b.Db);

        var profil = await servis.DohvatiAsync(b.Ana.Id);

        Assert.NotNull(profil);
        Assert.Equal("Ana Marić", profil!.PunoIme);
        Assert.Equal("AM", profil.Inicijali);
        Assert.Null(await servis.DohvatiAsync(9999));
    }

    // --- profilna slika ---

    [Fact]
    public async Task Slika_ValjanaSeSpremaIUpisujeUBazu()
    {
        using var b = new TestBaza();
        var pohrana = new LaznaPohrana();
        var servis = NoviServis(b, pohrana);

        var rezultat = await servis.PostaviAsync(b.Ana.Id, ValjanPng(), "profil.png");

        Assert.True(rezultat.Uspjeh);
        var k = await b.Db.Korisnici.AsNoTracking().SingleAsync(x => x.Id == b.Ana.Id);
        Assert.Equal(pohrana.Spremljeno.Single(), k.ProfilnaSlikaUrl);
        Assert.StartsWith("/profilne-slike/", k.ProfilnaSlikaUrl);
    }

    [Fact]
    public async Task Slika_NovaSlikaBriseStaru()
    {
        using var b = new TestBaza();
        var pohrana = new LaznaPohrana();
        var servis = NoviServis(b, pohrana);

        await servis.PostaviAsync(b.Ana.Id, ValjanPng(), "prva.png");
        var prvi = pohrana.Spremljeno.Single();
        await servis.PostaviAsync(b.Ana.Id, ValjanPng(), "druga.png");

        Assert.Equal(new[] { prvi }, pohrana.Obrisano);
        var k = await b.Db.Korisnici.AsNoTracking().SingleAsync(x => x.Id == b.Ana.Id);
        Assert.NotEqual(prvi, k.ProfilnaSlikaUrl);
    }

    [Fact]
    public async Task Slika_LazniSadrzajSeOdbijaINistaSeNeSprema()
    {
        using var b = new TestBaza();
        var pohrana = new LaznaPohrana();
        var servis = NoviServis(b, pohrana);

        var tekst = new MemoryStream("ovo nije slika"u8.ToArray());
        var rezultat = await servis.PostaviAsync(b.Ana.Id, tekst, "profil.png");

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(pohrana.Spremljeno);
        var k = await b.Db.Korisnici.AsNoTracking().SingleAsync(x => x.Id == b.Ana.Id);
        Assert.Null(k.ProfilnaSlikaUrl);
    }

    [Fact]
    public async Task Slika_PrevelikaSeOdbija()
    {
        using var b = new TestBaza();
        var pohrana = new LaznaPohrana();
        var servis = NoviServis(b, pohrana);

        var rezultat = await servis.PostaviAsync(b.Ana.Id,
            ValjanPng((int)NajviseDvaMbSlike.Granica + 1), "profil.png");

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(pohrana.Spremljeno);
    }

    [Fact]
    public async Task Slika_NeispravanFormatSeOdbija()
    {
        using var b = new TestBaza();
        var pohrana = new LaznaPohrana();
        var servis = NoviServis(b, pohrana);

        var rezultat = await servis.PostaviAsync(b.Ana.Id, ValjanPng(), "profil.gif");

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(pohrana.Spremljeno);
    }

    [Fact]
    public async Task Slika_UklanjanjeBriseUrlIDatoteku()
    {
        using var b = new TestBaza();
        var pohrana = new LaznaPohrana();
        var servis = NoviServis(b, pohrana);
        await servis.PostaviAsync(b.Ana.Id, ValjanPng(), "profil.png");
        var url = pohrana.Spremljeno.Single();

        var rezultat = await servis.UkloniAsync(b.Ana.Id);

        Assert.True(rezultat.Uspjeh);
        Assert.Equal(new[] { url }, pohrana.Obrisano);
        var k = await b.Db.Korisnici.AsNoTracking().SingleAsync(x => x.Id == b.Ana.Id);
        Assert.Null(k.ProfilnaSlikaUrl);
    }

    [Fact]
    public async Task Slika_UklanjanjeBezSlikeJeUspjehBezBrisanja()
    {
        using var b = new TestBaza();
        var pohrana = new LaznaPohrana();
        var servis = NoviServis(b, pohrana);

        var rezultat = await servis.UkloniAsync(b.Ana.Id);

        Assert.True(rezultat.Uspjeh);
        Assert.Empty(pohrana.Obrisano);
    }
}
