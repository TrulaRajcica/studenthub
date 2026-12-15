using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Racun;
using StudentHub.Web.Services.Suradnja.Ponude;
using StudentHub.Web.Services.Suradnja.Ponude.Obavijesti;

namespace StudentHub.Tests;

/// <summary>
/// TIM4-68: slanje i povlacenje ponude za suradnju.
///
/// Kriteriji prihvacanja:
///  1. student salje ponudu s popratnom porukom na otvoren oglas TUDEG projekta;
///  2. najvise jedna aktivna ponuda po kandidatu na istom oglasu, a clan tima ne salje ponudu;
///  3. student povlaci VLASTITU ponudu i vlasnik projekta o tome dobiva obavijest.
///
/// U testu je Ana vlasnica projekta, a Ivan kandidat.
/// </summary>
public class PonudeTesti
{
    // --- kriterij 1: slanje ponude ---

    [Fact]
    public async Task Slanje_NaTudOtvorenOglas_SpremaPonuduNaCekanju()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        var snimac = new SnimacObavijesti();

        var rezultat = await b.Slanje(snimac).PosaljiAsync(oglas.Id, b.Ivan.Id, "Radio sam na sličnom projektu.");

        Assert.True(rezultat.Uspjeh);

        var ponuda = await b.Db.Ponude.SingleAsync();
        Assert.Equal(oglas.Id, ponuda.OglasId);
        Assert.Equal(b.Ivan.Id, ponuda.KandidatId);
        Assert.Equal(StatusPonude.NaCekanju, ponuda.Status);
        Assert.Equal("Radio sam na sličnom projektu.", ponuda.Poruka);
        Assert.Null(ponuda.DatumOdluke);
    }

    [Fact]
    public async Task Slanje_BezPoruke_Odbijeno()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();

        var rezultat = await b.Slanje(new SnimacObavijesti()).PosaljiAsync(oglas.Id, b.Ivan.Id, "   ");

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Poruka", rezultat.Polje);   // greska ide na polje obrasca, ne u sazetak
        Assert.Empty(b.Db.Ponude);
    }

    [Fact]
    public async Task Slanje_PredugaPoruka_Odbijeno()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();

        var rezultat = await b.Slanje(new SnimacObavijesti())
            .PosaljiAsync(oglas.Id, b.Ivan.Id, new string('a', 1001));

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Ponude);
    }

    [Fact]
    public async Task Slanje_NaVlastitiProjekt_Odbijeno()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();

        // Ana je vlasnica projekta na kojem je oglas
        var rezultat = await b.Slanje(new SnimacObavijesti()).PosaljiAsync(oglas.Id, b.Ana.Id, "Prijavljujem se.");

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Ponude);
    }

    [Fact]
    public async Task Slanje_NaZatvorenOglas_Odbijeno()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas(status: StatusOglasa.Zatvoren);

        var rezultat = await b.Slanje(new SnimacObavijesti()).PosaljiAsync(oglas.Id, b.Ivan.Id, "Prijavljujem se.");

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Ponude);
    }

    [Fact]
    public async Task Slanje_NaOglasBezSlobodnihMjesta_Odbijeno()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        oglas.BrojSlobodnihMjesta = 0;
        await b.Db.SaveChangesAsync();

        var rezultat = await b.Slanje(new SnimacObavijesti()).PosaljiAsync(oglas.Id, b.Ivan.Id, "Prijavljujem se.");

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Ponude);
    }

    [Fact]
    public async Task Slanje_NaNepostojeciOglas_Odbijeno()
    {
        using var b = new TestBaza();

        var rezultat = await b.Slanje(new SnimacObavijesti()).PosaljiAsync(999, b.Ivan.Id, "Prijavljujem se.");

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Ponude);
    }

    // --- kriterij 2: jedna aktivna ponuda, clan tima ne salje ---

    [Fact]
    public async Task Slanje_DrugiPutNaIstiOglas_Odbijeno()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        var slanje = b.Slanje(new SnimacObavijesti());

        await slanje.PosaljiAsync(oglas.Id, b.Ivan.Id, "Prva poruka.");
        var drugi = await slanje.PosaljiAsync(oglas.Id, b.Ivan.Id, "Druga poruka.");

        Assert.False(drugi.Uspjeh);
        Assert.Equal(1, await b.Db.Ponude.CountAsync());
    }

    [Fact]
    public async Task Slanje_NakonPovlacenja_PonovnoProlazi()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        var snimac = new SnimacObavijesti();

        await b.Slanje(snimac).PosaljiAsync(oglas.Id, b.Ivan.Id, "Prva poruka.");
        var prva = await b.Db.Ponude.SingleAsync();
        await b.Povlacenje(snimac).PovuciAsync(prva.Id, b.Ivan.Id);

        // povucena ponuda nije aktivna, pa ni pravilo ni jedinstveni indeks u bazi ne smiju smetati
        var ponovno = await b.Slanje(snimac).PosaljiAsync(oglas.Id, b.Ivan.Id, "Druga poruka.");

        Assert.True(ponovno.Uspjeh);
        Assert.Equal(2, await b.Db.Ponude.CountAsync());
        Assert.Equal(1, await b.Db.Ponude.CountAsync(p => p.Status == StatusPonude.NaCekanju));
    }

    [Fact]
    public async Task Baza_DvijeAktivnePonudeIstogKandidata_NeProlaze()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        b.DodajPonudu(oglas, b.Ivan);

        // zaobilazimo servis: provjeravamo da i sama baza drzi pravilo, za slucaj dva istovremena zahtjeva
        b.Db.Ponude.Add(new Ponuda { OglasId = oglas.Id, KandidatId = b.Ivan.Id, Poruka = "Druga." });

        await Assert.ThrowsAsync<DbUpdateException>(() => b.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task Baza_PovucenaIAktivnaPonuda_MoguStajatiZajedno()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        b.DodajPonudu(oglas, b.Ivan, StatusPonude.Povucena);

        b.DodajPonudu(oglas, b.Ivan);   // djelomicni indeks gleda samo ponude na cekanju

        Assert.Equal(2, await b.Db.Ponude.CountAsync());
    }

    [Fact]
    public async Task Slanje_ClanTima_Odbijeno()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        b.DodajUTim(b.Ivan);

        var rezultat = await b.Slanje(new SnimacObavijesti()).PosaljiAsync(oglas.Id, b.Ivan.Id, "Prijavljujem se.");

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Ponude);
    }

    [Fact]
    public async Task Slanje_DrugiKandidatNaIstiOglas_Prolazi()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        var slanje = b.Slanje(new SnimacObavijesti());

        await slanje.PosaljiAsync(oglas.Id, b.Ivan.Id, "Ivanova poruka.");
        var drugi = await slanje.PosaljiAsync(oglas.Id, b.Admin.Id, "Adminova poruka.");

        Assert.True(drugi.Uspjeh);
        Assert.Equal(2, await b.Db.Ponude.CountAsync());
    }

    // --- kriterij 3: povlacenje vlastite ponude ---

    [Fact]
    public async Task Povlacenje_VlastitePonude_MijenjaStatusIBiljeziDatum()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        var ponuda = b.DodajPonudu(oglas, b.Ivan);

        var rezultat = await b.Povlacenje(new SnimacObavijesti()).PovuciAsync(ponuda.Id, b.Ivan.Id);

        Assert.True(rezultat.Uspjeh);

        var spremljena = await b.Db.Ponude.SingleAsync();
        Assert.Equal(StatusPonude.Povucena, spremljena.Status);
        Assert.NotNull(spremljena.DatumOdluke);
    }

    [Fact]
    public async Task Povlacenje_TudePonude_Odbijeno()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        var ponuda = b.DodajPonudu(oglas, b.Ivan);

        // ni vlasnica projekta ne smije povuci tudu ponudu
        var rezultat = await b.Povlacenje(new SnimacObavijesti()).PovuciAsync(ponuda.Id, b.Ana.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal(StatusPonude.NaCekanju, (await b.Db.Ponude.SingleAsync()).Status);
    }

    [Fact]
    public async Task Povlacenje_VecPovuceenePonude_Odbijeno()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        var ponuda = b.DodajPonudu(oglas, b.Ivan, StatusPonude.Povucena);
        var snimac = new SnimacObavijesti();

        var rezultat = await b.Povlacenje(snimac).PovuciAsync(ponuda.Id, b.Ivan.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(snimac.Poslano);   // vlasnik ne smije dobiti drugu obavijest o istom povlacenju
    }

    [Fact]
    public async Task Povlacenje_PrihvacenePonude_Odbijeno()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        var ponuda = b.DodajPonudu(oglas, b.Ivan, StatusPonude.Prihvacena);

        var rezultat = await b.Povlacenje(new SnimacObavijesti()).PovuciAsync(ponuda.Id, b.Ivan.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal(StatusPonude.Prihvacena, (await b.Db.Ponude.SingleAsync()).Status);
    }

    [Fact]
    public async Task Povlacenje_NepostojecePonude_Odbijeno()
    {
        using var b = new TestBaza();

        var rezultat = await b.Povlacenje(new SnimacObavijesti()).PovuciAsync(999, b.Ivan.Id);

        Assert.False(rezultat.Uspjeh);
    }

    // --- obavijest vlasniku ---

    [Fact]
    public async Task Slanje_ObavjestavaVlasnikaSPopratnomPorukom()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        var snimac = new SnimacObavijesti();

        await b.Slanje(snimac).PosaljiAsync(oglas.Id, b.Ivan.Id, "Volim CSS.");

        var poruka = Assert.Single(snimac.Poslano);
        Assert.Equal(b.Ana.Email, poruka.PrimateljEmail);
        Assert.Contains(oglas.NazivUloge, poruka.Naslov);
        Assert.Contains("Ivan Novak", poruka.Tekst);
        Assert.Contains("Volim CSS.", poruka.Tekst);
    }

    [Fact]
    public async Task Povlacenje_ObavjestavaVlasnika()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        var ponuda = b.DodajPonudu(oglas, b.Ivan);
        var snimac = new SnimacObavijesti();

        await b.Povlacenje(snimac).PovuciAsync(ponuda.Id, b.Ivan.Id);

        var poruka = Assert.Single(snimac.Poslano);
        Assert.Equal(b.Ana.Email, poruka.PrimateljEmail);
        Assert.Contains("povučena", poruka.Tekst);
        Assert.DoesNotContain("Postojeća poruka", poruka.Tekst);   // popratna poruka ide samo uz novu ponudu
    }

    [Fact]
    public async Task Odbijeno_Slanje_NeSaljeObavijest()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        var snimac = new SnimacObavijesti();

        await b.Slanje(snimac).PosaljiAsync(oglas.Id, b.Ivan.Id, "");

        Assert.Empty(snimac.Poslano);
        Assert.Equal(0, snimac.BrojStvorenihKanala);
    }

    [Fact]
    public async Task ObavijestKojaNeProde_NeRusiSpremljenuPonudu()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        var snimac = new SnimacObavijesti { KanalBacaGresku = true };

        var rezultat = await b.Slanje(snimac).PosaljiAsync(oglas.Id, b.Ivan.Id, "Prijavljujem se.");

        // ponuda je spremljena prije slanja i ne smije propasti zbog kvara na kanalu
        Assert.True(rezultat.Uspjeh);
        Assert.Equal(1, await b.Db.Ponude.CountAsync());
    }

    // --- oblikovni obrasci ---

    /// <summary>FACTORY METHOD: nadrazred trazi kanal od podrazreda, i to za svaku obavijest posebno.</summary>
    [Fact]
    public async Task FactoryMethod_KanalSeTraziZaSvakuObavijest()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas();
        var snimac = new SnimacObavijesti();

        await b.Slanje(snimac).PosaljiAsync(oglas.Id, b.Ivan.Id, "Prijavljujem se.");
        var ponuda = await b.Db.Ponude.SingleAsync();
        await b.Povlacenje(snimac).PovuciAsync(ponuda.Id, b.Ivan.Id);

        Assert.Equal(2, snimac.BrojStvorenihKanala);
        Assert.Equal(2, snimac.Poslano.Count);
    }

    /// <summary>ADAPTER: PorukaKanala (nasa) prevodi se u PorukaEmaila (postojeca), bez ijedne druge promjene.</summary>
    [Fact]
    public async Task Adapter_PrevodiPorukuKanalaUEmail()
    {
        var posiljatelj = new SnimacEmaila();
        IKanalObavijesti kanal = new EmailKanalAdapter(posiljatelj);

        await kanal.PosaljiAsync(new PorukaKanala("ana@test.hr", "Ana", "Naslov", "Tijelo poruke"));

        var email = Assert.Single(posiljatelj.Poslano);
        Assert.Equal(new PorukaEmaila("ana@test.hr", "Naslov", "Tijelo poruke"), email);
    }

    /// <summary>ADAPTER: greska posiljatelja ide dalje - adapter je ne hvata, to radi obavjestavac.</summary>
    [Fact]
    public async Task Adapter_NeHvataGreskuPosiljatelja()
    {
        var posiljatelj = new SnimacEmaila { BaciGresku = true };
        IKanalObavijesti kanal = new EmailKanalAdapter(posiljatelj);

        await Assert.ThrowsAsync<EmailNijePoslanException>(
            () => kanal.PosaljiAsync(new PorukaKanala("ana@test.hr", "Ana", "Naslov", "Tijelo")));
    }

    /// <summary>
    /// TEMPLATE METHOD: kostur obrade je isti i kad nema nijednog pravila.
    /// Bez pravila prolazi i ono sto bi inace bilo odbijeno - znaci da provjere doista stoje
    /// u pravilima, a ne u samoj obradi (OCP).
    /// </summary>
    [Fact]
    public async Task TemplateMethod_BezPravila_KosturRadiIPropustaOnoStoPravilaOdbijaju()
    {
        using var b = new TestBaza();
        var oglas = b.DodajOglas(status: StatusOglasa.Zatvoren);
        var snimac = new SnimacObavijesti();

        var rezultat = await b.SlanjeBezPravila(snimac).PosaljiAsync(oglas.Id, b.Ana.Id, "");

        Assert.True(rezultat.Uspjeh);
        Assert.Equal(1, await b.Db.Ponude.CountAsync());
        Assert.Single(snimac.Poslano);   // isti koraci istim redom, bez obzira na pravila
    }
}
