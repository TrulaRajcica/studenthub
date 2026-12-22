using System.Net;
using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Models;

namespace StudentHub.Tests.Integracija;

/// <summary>
/// Integracijski testovi PonudeControllera (TIM4-206, modul 3).
///
/// Bez ijednog dublera: zahtjev prolazi kroz usmjeravanje, prijavni cookie, antiforgery
/// provjeru, kontroler, template metodu <c>ObradaPonude</c>, sva pravila slanja i
/// povlacenja, obavijest vlasniku i pravu EF Core bazu. Provjerava se i odgovor
/// i stanje u bazi.
///
/// Ovaj kontroler se namjerno pokriva samo integracijski: SlanjePonude i PovlacenjePonude
/// su konkretne klase s ne-virtualnim metodama (template metoda), pa ih Moq ne moze
/// zamijeniti. Dvojnici se za taj dio koriste na razini servisa, u PonudeTesti.cs.
///
/// Svaki test radi svoj projekt i svoj oglas. Klasa dijeli jednu bazu, pa bi rad nad
/// zajednickim zapisima znacio da rezultat ovisi o redoslijedu izvodenja.
/// </summary>
public class PonudeControllerIntegracijskiTesti : IClassFixture<StudentHubAplikacija>
{
    private readonly StudentHubAplikacija _aplikacija;

    public PonudeControllerIntegracijskiTesti(StudentHubAplikacija aplikacija) => _aplikacija = aplikacija;

    // ---------- pomocnici ----------

    /// <summary>Objavljen projekt u vlasnistvu prijavljenog korisnika, kroz pravi obrazac.</summary>
    private async Task<int> StvoriProjektAsync(HttpClient vlasnik, string naziv)
    {
        var token = await StudentHubAplikacija.TokenAsync(vlasnik, "/Projekti/Novi");
        var kategorijaId = await _aplikacija.UBaziAsync(db => db.Kategorije.Select(k => k.Id).FirstAsync());

        var odgovor = await vlasnik.PostAsync("/Projekti/Novi", StudentHubAplikacija.Obrazac(new()
        {
            ["Naziv"] = naziv,
            ["Opis"] = "Projekt nastao kroz integracijski test ponuda.",
            ["KategorijaId"] = kategorijaId.ToString(),
            ["Objavi"] = "true",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);

        return await _aplikacija.UBaziAsync(db =>
            db.Projekti.Where(p => p.Naziv == naziv).Select(p => p.Id).FirstAsync());
    }

    /// <summary>Otvoren oglas na projektu, kroz pravi obrazac OglasiControllera.</summary>
    private async Task<int> StvoriOglasAsync(HttpClient vlasnik, int projektId, string nazivUloge, int brojMjesta = 1)
    {
        var token = await StudentHubAplikacija.TokenAsync(vlasnik, "/Projekti/Novi");
        var vjestinaId = await _aplikacija.UBaziAsync(db => db.Vjestine.Select(v => v.Id).FirstAsync());

        var odgovor = await vlasnik.PostAsync("/Oglasi/Novi", StudentHubAplikacija.Obrazac(new()
        {
            ["ProjektId"] = projektId.ToString(),
            ["NazivUloge"] = nazivUloge,
            ["Opis"] = "Uloga nastala kroz integracijski test.",
            ["BrojMjesta"] = brojMjesta.ToString(),
            ["VjestinaIds"] = vjestinaId.ToString(),
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);

        return await _aplikacija.UBaziAsync(db =>
            db.Oglasi.Where(o => o.NazivUloge == nazivUloge).Select(o => o.Id).FirstAsync());
    }

    /// <summary>Projekt Ane s jednim otvorenim oglasom; vraca (projektId, oglasId).</summary>
    private async Task<(int ProjektId, int OglasId)> ProjektSOglasomAsync(string biljeg, int brojMjesta = 1)
    {
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Projekt {biljeg}");
        var oglasId = await StvoriOglasAsync(vlasnica, projektId, $"Uloga {biljeg}", brojMjesta);

        return (projektId, oglasId);
    }

    private static Task<HttpResponseMessage> PosaljiPonuduAsync(
        HttpClient kandidat, int oglasId, int projektId, string poruka, string token) =>
        kandidat.PostAsync("/Ponude/Posalji", StudentHubAplikacija.Obrazac(new()
        {
            ["OglasId"] = oglasId.ToString(),
            ["ProjektId"] = projektId.ToString(),
            ["Poruka"] = poruka,
            ["__RequestVerificationToken"] = token
        }));

    /// <summary>Posalji ponudu kao prijavljeni kandidat; token se dohvaca usput.</summary>
    private static async Task<HttpResponseMessage> PonudaAsync(
        HttpClient kandidat, int oglasId, int projektId, string poruka = "Zanima me ova uloga, imam iskustva.")
    {
        var token = await StudentHubAplikacija.TokenAsync(kandidat, "/Projekti/Novi");
        return await PosaljiPonuduAsync(kandidat, oglasId, projektId, poruka, token);
    }

    /// <summary>
    /// Slijedi preusmjeravanje i vraca HTML odredisne stranice, s porukom iz TempData.
    ///
    /// HTML se dekodira jer Razor nase dijakriticke znakove ispisuje kao brojcane entitete
    /// (&#x10D; za c s kvacicom), pa bi se inace poruke morale usporedivati u tom obliku.
    /// </summary>
    private static async Task<string> SlijediAsync(HttpClient klijent, HttpResponseMessage odgovor)
    {
        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
        var odrediste = odgovor.Headers.Location!.ToString();

        return WebUtility.HtmlDecode(await klijent.GetStringAsync(odrediste));
    }

    private static string Biljeg() => Guid.NewGuid().ToString("N")[..8];

    // ---------- slanje: prijava i antiforgery ----------

    [Fact]
    public async Task Posalji_bez_prijave_vodi_na_prijavu()
    {
        var (projektId, oglasId) = await ProjektSOglasomAsync(Biljeg());
        var gost = _aplikacija.StvoriKlijenta();
        var token = await StudentHubAplikacija.TokenAsync(gost, "/Racun/Prijava");

        var odgovor = await PosaljiPonuduAsync(gost, oglasId, projektId, "Htio bih se javiti.", token);

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
        Assert.Contains("/Racun/Prijava", odgovor.Headers.Location!.ToString());

        var ponuda = await _aplikacija.UBaziAsync(db => db.Ponude.AnyAsync(p => p.OglasId == oglasId));
        Assert.False(ponuda);
    }

    [Fact]
    public async Task Posalji_bez_tokena_vraca_400()
    {
        var (projektId, oglasId) = await ProjektSOglasomAsync(Biljeg());
        var kandidat = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);

        var odgovor = await kandidat.PostAsync("/Ponude/Posalji", StudentHubAplikacija.Obrazac(new()
        {
            ["OglasId"] = oglasId.ToString(),
            ["ProjektId"] = projektId.ToString(),
            ["Poruka"] = "Ponuda bez antiforgery tokena."
        }));

        Assert.Equal(HttpStatusCode.BadRequest, odgovor.StatusCode);
    }

    [Fact]
    public async Task Posalji_bez_oglasa_vraca_404()
    {
        var kandidat = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);

        var odgovor = await PonudaAsync(kandidat, oglasId: 0, projektId: 1);

        Assert.Equal(HttpStatusCode.NotFound, odgovor.StatusCode);
    }

    // ---------- slanje: sadrzaj obrasca ----------

    [Fact]
    public async Task Posalji_bez_poruke_vraca_gresku_i_ne_sprema_ponudu()
    {
        var biljeg = Biljeg();
        var (projektId, oglasId) = await ProjektSOglasomAsync(biljeg);
        var kandidat = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);

        var odgovor = await PonudaAsync(kandidat, oglasId, projektId, poruka: "");

        var html = await SlijediAsync(kandidat, odgovor);
        Assert.Contains("Napiši popratnu poruku uz ponudu.", html);
        Assert.False(await _aplikacija.UBaziAsync(db => db.Ponude.AnyAsync(p => p.OglasId == oglasId)));
    }

    [Fact]
    public async Task Posalji_predugu_poruku_vraca_je_u_obrazac()
    {
        var biljeg = Biljeg();
        var (projektId, oglasId) = await ProjektSOglasomAsync(biljeg);
        var kandidat = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);
        var preduga = new string('a', 1001);

        var odgovor = await PonudaAsync(kandidat, oglasId, projektId, preduga);

        // kriterij TIM4-68: napisani tekst se ne smije izgubiti zbog odbijene provjere
        var html = await SlijediAsync(kandidat, odgovor);
        Assert.Contains(preduga, html);
        Assert.False(await _aplikacija.UBaziAsync(db => db.Ponude.AnyAsync(p => p.OglasId == oglasId)));
    }

    [Fact]
    public async Task Posalji_ispravnu_ponudu_sprema_je_na_cekanje()
    {
        var biljeg = Biljeg();
        var (projektId, oglasId) = await ProjektSOglasomAsync(biljeg);
        var kandidat = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);

        var odgovor = await PonudaAsync(kandidat, oglasId, projektId, "Radio sam slican projekt.");

        var html = await SlijediAsync(kandidat, odgovor);
        Assert.Contains("Ponuda je poslana", html);

        var ponuda = await _aplikacija.UBaziAsync(db =>
            db.Ponude.SingleAsync(p => p.OglasId == oglasId));

        Assert.Equal(StatusPonude.NaCekanju, ponuda.Status);
        Assert.Equal("Radio sam slican projekt.", ponuda.Poruka);
    }

    // ---------- slanje: poslovna pravila ----------

    [Fact]
    public async Task Posalji_drugu_ponudu_na_isti_oglas_vraca_gresku()
    {
        var biljeg = Biljeg();
        var (projektId, oglasId) = await ProjektSOglasomAsync(biljeg, brojMjesta: 3);
        var kandidat = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);

        await PonudaAsync(kandidat, oglasId, projektId, "Prva ponuda.");
        var druga = await PonudaAsync(kandidat, oglasId, projektId, "Druga ponuda.");

        var html = await SlijediAsync(kandidat, druga);
        Assert.Contains("Već imaš poslanu ponudu", html);
        Assert.Equal(1, await _aplikacija.UBaziAsync(db => db.Ponude.CountAsync(p => p.OglasId == oglasId)));
    }

    [Fact]
    public async Task Posalji_na_zatvoreni_oglas_vraca_gresku()
    {
        var biljeg = Biljeg();
        var (projektId, oglasId) = await ProjektSOglasomAsync(biljeg);

        // nema akcije koja zatvara oglas, pa se stanje postavlja izravno u bazi
        await _aplikacija.UBaziAsync(async db =>
        {
            var oglas = await db.Oglasi.SingleAsync(o => o.Id == oglasId);
            oglas.Status = StatusOglasa.Zatvoren;
            return await db.SaveChangesAsync();
        });

        var kandidat = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);
        var odgovor = await PonudaAsync(kandidat, oglasId, projektId);

        var html = await SlijediAsync(kandidat, odgovor);
        Assert.Contains("više ne prima ponude", html);
        Assert.False(await _aplikacija.UBaziAsync(db => db.Ponude.AnyAsync(p => p.OglasId == oglasId)));
    }

    [Fact]
    public async Task Posalji_na_popunjeni_oglas_vraca_gresku()
    {
        var biljeg = Biljeg();
        var (projektId, oglasId) = await ProjektSOglasomAsync(biljeg);

        await _aplikacija.UBaziAsync(async db =>
        {
            var oglas = await db.Oglasi.SingleAsync(o => o.Id == oglasId);
            oglas.BrojSlobodnihMjesta = 0;
            return await db.SaveChangesAsync();
        });

        var kandidat = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);
        var odgovor = await PonudaAsync(kandidat, oglasId, projektId);

        var html = await SlijediAsync(kandidat, odgovor);
        Assert.Contains("nema slobodnih mjesta", html);
    }

    [Fact]
    public async Task Posalji_na_vlastiti_projekt_vraca_gresku()
    {
        var biljeg = Biljeg();
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Projekt {biljeg}");
        var oglasId = await StvoriOglasAsync(vlasnica, projektId, $"Uloga {biljeg}");

        var odgovor = await PonudaAsync(vlasnica, oglasId, projektId, "Javljam se na svoj oglas.");

        var html = await SlijediAsync(vlasnica, odgovor);
        Assert.Contains("vlastiti projekt", html);
        Assert.False(await _aplikacija.UBaziAsync(db => db.Ponude.AnyAsync(p => p.OglasId == oglasId)));
    }

    // ---------- povlacenje ----------

    [Fact]
    public async Task Povuci_bez_prijave_vodi_na_prijavu()
    {
        var gost = _aplikacija.StvoriKlijenta();
        var token = await StudentHubAplikacija.TokenAsync(gost, "/Racun/Prijava");

        var odgovor = await gost.PostAsync("/Ponude/1/Povuci", StudentHubAplikacija.Obrazac(new()
        {
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
        Assert.Contains("/Racun/Prijava", odgovor.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Povuci_vlastitu_ponudu_mijenja_status_u_povucenu()
    {
        var biljeg = Biljeg();
        var (projektId, oglasId) = await ProjektSOglasomAsync(biljeg);
        var kandidat = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);
        await PonudaAsync(kandidat, oglasId, projektId, "Ponuda koju cu povuci.");

        var ponudaId = await _aplikacija.UBaziAsync(db =>
            db.Ponude.Where(p => p.OglasId == oglasId).Select(p => p.Id).SingleAsync());

        var token = await StudentHubAplikacija.TokenAsync(kandidat, "/Projekti/Novi");
        var odgovor = await kandidat.PostAsync($"/Ponude/{ponudaId}/Povuci", StudentHubAplikacija.Obrazac(new()
        {
            ["__RequestVerificationToken"] = token
        }));

        var html = await SlijediAsync(kandidat, odgovor);
        Assert.Contains("Ponuda je povučena", html);

        var status = await _aplikacija.UBaziAsync(db =>
            db.Ponude.Where(p => p.Id == ponudaId).Select(p => p.Status).SingleAsync());

        Assert.Equal(StatusPonude.Povucena, status);
    }

    [Fact]
    public async Task Povuci_tudju_ponudu_ne_mijenja_stanje()
    {
        var biljeg = Biljeg();
        var (projektId, oglasId) = await ProjektSOglasomAsync(biljeg);
        var kandidat = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);
        await PonudaAsync(kandidat, oglasId, projektId, "Ponuda Ivana.");

        var ponudaId = await _aplikacija.UBaziAsync(db =>
            db.Ponude.Where(p => p.OglasId == oglasId).Select(p => p.Id).SingleAsync());

        // Ana je vlasnica projekta, ali nije kandidat: tuda ponuda se tretira kao nepostojeca
        var netkoDrugi = await _aplikacija.PrijavljenKlijentAsync();
        var token = await StudentHubAplikacija.TokenAsync(netkoDrugi, "/Projekti/Novi");

        var odgovor = await netkoDrugi.PostAsync($"/Ponude/{ponudaId}/Povuci", StudentHubAplikacija.Obrazac(new()
        {
            ["__RequestVerificationToken"] = token
        }));

        var html = await SlijediAsync(netkoDrugi, odgovor);
        Assert.Contains("Ponuda ne postoji", html);

        var status = await _aplikacija.UBaziAsync(db =>
            db.Ponude.Where(p => p.Id == ponudaId).Select(p => p.Status).SingleAsync());

        Assert.Equal(StatusPonude.NaCekanju, status);
    }

    // ---------- moje ponude ----------

    [Fact]
    public async Task Moje_bez_prijave_vodi_na_prijavu()
    {
        var gost = _aplikacija.StvoriKlijenta();

        var odgovor = await gost.GetAsync("/Ponude/Moje");

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
        Assert.Contains("/Racun/Prijava", odgovor.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Moje_prikazuje_poslanu_ponudu_s_obrascem_za_povlacenje()
    {
        var biljeg = Biljeg();
        var (projektId, oglasId) = await ProjektSOglasomAsync(biljeg);
        var kandidat = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);
        await PonudaAsync(kandidat, oglasId, projektId, "Ponuda na popisu.");

        var html = await kandidat.GetStringAsync("/Ponude/Moje");

        Assert.Contains($"Uloga {biljeg}", html);
        Assert.Contains("/Povuci", html);
    }
}
