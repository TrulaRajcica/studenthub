using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Profil;
using StudentHub.Web.Services.Profil.Privatnost;
using StudentHub.Web.Services.Profil.Privatnost.Prikaz;
using StudentHub.Web.Services.Profil.Privatnost.Strategije;
using StudentHub.Web.Services.Vjestine;

namespace StudentHub.Tests;

/// <summary>Privatnost i vidljivost profila (TIM4-138): Singleton katalog, Strategy po razini i Decorator po dijelu profila.</summary>
public class PrivatnostTesti
{
    private static readonly IStrategijaVidljivosti[] SveStrategije =
        { new SviVide(), new SamoPrijavljeni(), new SamoSuradnici(), new Nitko() };

    private static IProvjeraVidljivosti Provjera() => new ProvjeraVidljivosti(SveStrategije, new KatalogRazinaVidljivosti());

    private static SastavljacPrikaza Sastavljac(TestBaza b) => new(
        b.Db,
        new VjestineKorisnikaServis(b.Db, Array.Empty<IPraviloOdabiraVjestina>()),
        Provjera(),
        new ProvjeraSuradnje(b.Db));

    private static PregledProfilaServis Pregled(TestBaza b) => new(b.Db, Sastavljac(b));
    private static PretragaKorisnikaServis Pretraga(TestBaza b) => new(b.Db, Sastavljac(b));

    private static async Task PostaviAsync(TestBaza b, Korisnik k,
        RazinaVidljivosti? profil = null, RazinaVidljivosti? email = null,
        RazinaVidljivosti? vjestine = null, RazinaVidljivosti? projekti = null)
    {
        var zapis = await b.Db.Korisnici.SingleAsync(x => x.Id == k.Id);
        zapis.VidljivostProfila = profil ?? zapis.VidljivostProfila;
        zapis.VidljivostEmaila = email ?? zapis.VidljivostEmaila;
        zapis.VidljivostVjestina = vjestine ?? zapis.VidljivostVjestina;
        zapis.VidljivostProjekata = projekti ?? zapis.VidljivostProjekata;
        await b.Db.SaveChangesAsync();
    }

    private static async Task DodajVjesticuAsync(TestBaza b, Korisnik k, string naziv)
    {
        var v = new Vjestina { Naziv = naziv };
        b.Db.Vjestine.Add(v);
        await b.Db.SaveChangesAsync();
        b.Db.KorisnikVjestine.Add(new KorisnikVjestina { KorisnikId = k.Id, VjestinaId = v.Id });
        await b.Db.SaveChangesAsync();
    }

    // --- Singleton: katalog razina ---

    [Fact]
    public void Katalog_SadrziSveRazineOdOtvorenijeKaZatvorenijoj()
    {
        var katalog = new KatalogRazinaVidljivosti();

        Assert.Equal(
            new[] { RazinaVidljivosti.Javno, RazinaVidljivosti.SamoPrijavljeni, RazinaVidljivosti.SamoSuradnici, RazinaVidljivosti.Privatno },
            katalog.Razine.Select(r => r.Razina));
    }

    [Fact]
    public void Katalog_NePoznajeBrojkuKojaNijeRazina()
    {
        var katalog = new KatalogRazinaVidljivosti();

        Assert.False(katalog.JePoznata((RazinaVidljivosti)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => katalog.Opis((RazinaVidljivosti)99));
    }

    [Fact]
    public void Katalog_ZadaneVrijednostiOdgovarajuNovomKorisniku()
    {
        var katalog = new KatalogRazinaVidljivosti();
        var novi = new Korisnik();

        Assert.Equal(katalog.Zadano(DioProfila.Profil), novi.VidljivostProfila);
        Assert.Equal(katalog.Zadano(DioProfila.Email), novi.VidljivostEmaila);
        Assert.Equal(katalog.Zadano(DioProfila.Vjestine), novi.VidljivostVjestina);
        Assert.Equal(katalog.Zadano(DioProfila.Projekti), novi.VidljivostProjekata);
    }

    // --- Strategy: tko smije vidjeti ---

    [Theory]
    [InlineData(RazinaVidljivosti.Javno, false, false, true)]
    [InlineData(RazinaVidljivosti.Javno, true, false, true)]
    [InlineData(RazinaVidljivosti.SamoPrijavljeni, false, false, false)]
    [InlineData(RazinaVidljivosti.SamoPrijavljeni, true, false, true)]
    [InlineData(RazinaVidljivosti.SamoSuradnici, false, true, false)]   // neprijavljen nije suradnik, ma sto bilo
    [InlineData(RazinaVidljivosti.SamoSuradnici, true, false, false)]
    [InlineData(RazinaVidljivosti.SamoSuradnici, true, true, true)]
    [InlineData(RazinaVidljivosti.Privatno, true, true, false)]
    public void Strategije_OdlucujuPoRazini(RazinaVidljivosti razina, bool prijavljen, bool suradnik, bool ocekivano)
    {
        var kontekst = new KontekstGledanja(VlasnikId: 1, GledateljId: prijavljen ? 2 : null, DijeleProjekt: suradnik);

        Assert.Equal(ocekivano, Provjera().Smije(razina, kontekst));
    }

    [Fact]
    public void Provjera_BacaAkoRazinaNemaStrategiju()
    {
        Assert.Throws<InvalidOperationException>(() =>
            new ProvjeraVidljivosti(new IStrategijaVidljivosti[] { new SviVide() }, new KatalogRazinaVidljivosti()));
    }

    // --- Decorator: skrivanje dijelova ---

    private static IPrikazProfila Potpun() => new OsnovniPrikazProfila(
        new PodaciProfila(1, "Ana", "Marić", "ana@test.hr", "Bio", null, DateTime.UtcNow),
        new[] { "C#" },
        new[] { new ProjektSazetak(7, "Projekt") });

    [Fact]
    public void Dekoratori_SlazuSeUBiloKojojKombinaciji()
    {
        var prikaz = new SakrijProjekte(new SakrijEmail(Potpun()));

        Assert.Null(prikaz.Email);
        Assert.Empty(prikaz.Projekti);
        Assert.Equal(new[] { "C#" }, prikaz.Vjestine);        // nesakriveno ostaje
        Assert.Equal("Ana Marić", prikaz.PunoIme);
        Assert.True(prikaz.SkriveniDijelovi.SetEquals(new[] { DioProfila.Email, DioProfila.Projekti }));
    }

    [Fact]
    public void Dekorator_NeMijenjaOmotaniPrikaz()
    {
        var original = Potpun();

        _ = new SakrijVjestine(new SakrijEmail(original));

        Assert.Equal("ana@test.hr", original.Email);
        Assert.Single(original.Vjestine);
        Assert.Empty(original.SkriveniDijelovi);
    }

    // --- postavke privatnosti (TIM4-152) ---

    [Fact]
    public async Task Postavke_SpremajuSveCetiriRazine()
    {
        using var b = new TestBaza();
        var servis = new PostavkePrivatnostiServis(b.Db, new KatalogRazinaVidljivosti());

        var rezultat = await servis.SpremiAsync(b.Ana.Id, new PostavkeVidljivosti(
            RazinaVidljivosti.SamoPrijavljeni, RazinaVidljivosti.Privatno,
            RazinaVidljivosti.SamoSuradnici, RazinaVidljivosti.Javno));

        Assert.True(rezultat.Uspjeh);
        var p = await servis.DohvatiAsync(b.Ana.Id);
        Assert.Equal(new PostavkeVidljivosti(
            RazinaVidljivosti.SamoPrijavljeni, RazinaVidljivosti.Privatno,
            RazinaVidljivosti.SamoSuradnici, RazinaVidljivosti.Javno), p);
    }

    [Fact]
    public async Task Postavke_OdbijajuNepoznatuRazinuINistaNeMijenjaju()
    {
        using var b = new TestBaza();
        var servis = new PostavkePrivatnostiServis(b.Db, new KatalogRazinaVidljivosti());
        var prije = await servis.DohvatiAsync(b.Ana.Id);

        var rezultat = await servis.SpremiAsync(b.Ana.Id, prije! with { Email = (RazinaVidljivosti)99 });

        Assert.False(rezultat.Uspjeh);
        Assert.Equal(prije, await servis.DohvatiAsync(b.Ana.Id));
    }

    [Fact]
    public async Task Postavke_NepostojeciKorisnikJeGreska()
    {
        using var b = new TestBaza();
        var servis = new PostavkePrivatnostiServis(b.Db, new KatalogRazinaVidljivosti());

        var rezultat = await servis.SpremiAsync(9999, new PostavkeVidljivosti(
            RazinaVidljivosti.Javno, RazinaVidljivosti.Javno, RazinaVidljivosti.Javno, RazinaVidljivosti.Javno));

        Assert.False(rezultat.Uspjeh);
    }

    // --- prikaz tudeg profila (TIM4-153) ---

    [Fact]
    public async Task Pregled_NepostojeciKorisnikNijePronadjen()
    {
        using var b = new TestBaza();

        var r = await Pregled(b).PregledajAsync(9999, b.Ivan.Id);

        Assert.Equal(StatusPregleda.NijePronadjen, r.Status);
    }

    [Fact]
    public async Task Pregled_ZadanePostavke_PosjetiteljNeVidiEmailAliPrijavljeniVidi()
    {
        using var b = new TestBaza();

        var posjetitelj = await Pregled(b).PregledajAsync(b.Ana.Id, null);
        var prijavljeni = await Pregled(b).PregledajAsync(b.Ana.Id, b.Ivan.Id);

        Assert.Equal(StatusPregleda.Ok, posjetitelj.Status);
        Assert.Null(posjetitelj.Prikaz!.Email);
        Assert.Contains(DioProfila.Email, posjetitelj.Prikaz.SkriveniDijelovi);
        Assert.Equal("ana@test.hr", prijavljeni.Prikaz!.Email);
    }

    [Fact]
    public async Task Pregled_ProfilSamoZaPrijavljene_PosjetiteljDobivaZahtjevZaPrijavu()
    {
        using var b = new TestBaza();
        await PostaviAsync(b, b.Ana, profil: RazinaVidljivosti.SamoPrijavljeni);

        var r = await Pregled(b).PregledajAsync(b.Ana.Id, null);

        Assert.Equal(StatusPregleda.ZahtijevaPrijavu, r.Status);
        Assert.Null(r.Prikaz);
    }

    [Fact]
    public async Task Pregled_PrivatanProfil_NedostupanJeSvimaOsimVlasnika()
    {
        using var b = new TestBaza();
        await PostaviAsync(b, b.Ana, profil: RazinaVidljivosti.Privatno);

        Assert.Equal(StatusPregleda.Nedostupan, (await Pregled(b).PregledajAsync(b.Ana.Id, null)).Status);
        Assert.Equal(StatusPregleda.Nedostupan, (await Pregled(b).PregledajAsync(b.Ana.Id, b.Ivan.Id)).Status);
        Assert.Equal(StatusPregleda.Ok, (await Pregled(b).PregledajAsync(b.Ana.Id, b.Ana.Id)).Status);
    }

    [Fact]
    public async Task Pregled_VlasnikUvijekVidiSveSvoje()
    {
        using var b = new TestBaza();
        await PostaviAsync(b, b.Ana, RazinaVidljivosti.Privatno, RazinaVidljivosti.Privatno,
            RazinaVidljivosti.Privatno, RazinaVidljivosti.Privatno);
        await DodajVjesticuAsync(b, b.Ana, "Backend");

        var p = (await Pregled(b).PregledajAsync(b.Ana.Id, b.Ana.Id)).Prikaz!;

        Assert.Equal("ana@test.hr", p.Email);
        Assert.Equal(new[] { "Backend" }, p.Vjestine);
        Assert.Single(p.Projekti);
        Assert.Empty(p.SkriveniDijelovi);
    }

    [Fact]
    public async Task Pregled_SkrivaTocnoDioKojiJeZatvoren()
    {
        using var b = new TestBaza();
        await DodajVjesticuAsync(b, b.Ana, "Backend");
        await PostaviAsync(b, b.Ana, vjestine: RazinaVidljivosti.Privatno);

        var p = (await Pregled(b).PregledajAsync(b.Ana.Id, b.Ivan.Id)).Prikaz!;

        Assert.Empty(p.Vjestine);
        Assert.Single(p.Projekti);                                  // projekti su i dalje javni
        Assert.Equal("ana@test.hr", p.Email);                       // prijavljen vidi e-mail
        Assert.True(p.SkriveniDijelovi.SetEquals(new[] { DioProfila.Vjestine }));
    }

    [Fact]
    public async Task Pregled_Projekti_SamoObjavljeniINeobrisani()
    {
        using var b = new TestBaza();   // Ana ima objavljen projekt, skicu i obrisan projekt

        var p = (await Pregled(b).PregledajAsync(b.Ana.Id, null)).Prikaz!;

        Assert.Equal(new[] { "Testni projekt" }, p.Projekti.Select(x => x.Naziv));
    }

    [Fact]
    public async Task Pregled_SamoSuradnici_VidiClanTimaAliNeStranac()
    {
        using var b = new TestBaza();
        await PostaviAsync(b, b.Ana, projekti: RazinaVidljivosti.SamoSuradnici);
        b.Db.ClanoviTima.Add(new ClanTima { ProjektId = b.Projekt.Id, KorisnikId = b.Ivan.Id });
        await b.Db.SaveChangesAsync();

        var ivan = (await Pregled(b).PregledajAsync(b.Ana.Id, b.Ivan.Id)).Prikaz!;
        var admin = (await Pregled(b).PregledajAsync(b.Ana.Id, b.Admin.Id)).Prikaz!;

        Assert.Single(ivan.Projekti);
        Assert.Empty(admin.Projekti);
        Assert.Contains(DioProfila.Projekti, admin.SkriveniDijelovi);
    }

    [Fact]
    public async Task Pregled_SuradniciSuIKolegeIzIstogTima()
    {
        using var b = new TestBaza();
        await PostaviAsync(b, b.Ivan, vjestine: RazinaVidljivosti.SamoSuradnici);
        b.Db.ClanoviTima.AddRange(
            new ClanTima { ProjektId = b.Projekt.Id, KorisnikId = b.Ivan.Id },
            new ClanTima { ProjektId = b.Projekt.Id, KorisnikId = b.Admin.Id });
        await DodajVjesticuAsync(b, b.Ivan, "Frontend");

        var admin = (await Pregled(b).PregledajAsync(b.Ivan.Id, b.Admin.Id)).Prikaz!;

        Assert.Equal(new[] { "Frontend" }, admin.Vjestine);
    }

    [Fact]
    public async Task Pregled_ObrisaniProjektNeCiniSuradnikom()
    {
        using var b = new TestBaza();
        await PostaviAsync(b, b.Ana, projekti: RazinaVidljivosti.SamoSuradnici);
        b.Db.ClanoviTima.Add(new ClanTima { ProjektId = b.Obrisan.Id, KorisnikId = b.Ivan.Id });
        await b.Db.SaveChangesAsync();

        var ivan = (await Pregled(b).PregledajAsync(b.Ana.Id, b.Ivan.Id)).Prikaz!;

        Assert.Empty(ivan.Projekti);
    }

    // --- pretraga korisnika (TIM4-153) ---

    [Fact]
    public async Task Pretraga_NalaziPoImenuBezObziraNaVelikaSlova()
    {
        using var b = new TestBaza();

        var rezultati = await Pretraga(b).TraziAsync("an", b.Ivan.Id);

        Assert.Contains(rezultati, r => r.Id == b.Ana.Id);
    }

    [Fact]
    public async Task Pretraga_PrazanUpitNeVracaNista()
    {
        using var b = new TestBaza();

        Assert.Empty(await Pretraga(b).TraziAsync("   ", b.Ivan.Id));
        Assert.Empty(await Pretraga(b).TraziAsync(null, b.Ivan.Id));
    }

    [Fact]
    public async Task Pretraga_IzostavljaProfileKojeGledateljNeSmijeVidjeti()
    {
        using var b = new TestBaza();
        await PostaviAsync(b, b.Ana, profil: RazinaVidljivosti.SamoPrijavljeni);

        Assert.Empty(await Pretraga(b).TraziAsync("Ana", null));
        Assert.Contains(await Pretraga(b).TraziAsync("Ana", b.Ivan.Id), r => r.Id == b.Ana.Id);
    }

    [Fact]
    public async Task Pretraga_PrimjenjujeSkrivanjeDijelovaNaRezultate()
    {
        using var b = new TestBaza();

        var ana = (await Pretraga(b).TraziAsync("Ana", null)).Single(r => r.Id == b.Ana.Id);

        Assert.Null(ana.Email);   // zadano je "samo prijavljeni"
    }

    [Fact]
    public async Task Pretraga_NeTraziPoEmailuPaSkrivenEmailSeNeMozeOtkriti()
    {
        using var b = new TestBaza();

        Assert.Empty(await Pretraga(b).TraziAsync("ana@test.hr", null));
    }

    [Fact]
    public async Task Pretraga_PosebniZnakoviSeTretirajuDoslovno()
    {
        using var b = new TestBaza();

        Assert.Empty(await Pretraga(b).TraziAsync("%", b.Ivan.Id));
    }
}
