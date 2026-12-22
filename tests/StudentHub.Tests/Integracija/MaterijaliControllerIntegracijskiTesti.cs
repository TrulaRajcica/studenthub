using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Models;

namespace StudentHub.Tests.Integracija;

/// <summary>
/// Integracijski testovi MaterijaliControllera (TIM4-61, TIM4-75, TIM4-205).
///
/// Bez mockova: datoteka se stvarno salje multipart zahtjevom, prolazi kroz pravila,
/// zapisuje se na disk kroz LokalnaPohranaDatoteka i upisuje u bazu. Disk je privremena
/// mapa koju <see cref="StudentHubAplikacija"/> koristi umjesto pravog wwwroota.
/// </summary>
public class MaterijaliControllerIntegracijskiTesti : IClassFixture<StudentHubAplikacija>
{
    private readonly StudentHubAplikacija _aplikacija;

    public MaterijaliControllerIntegracijskiTesti(StudentHubAplikacija aplikacija) => _aplikacija = aplikacija;

    private Task<int> ProjektIdAsync(string naziv = "Sustav za rezervaciju dvorana") =>
        _aplikacija.UBaziAsync(db => db.Projekti.Where(p => p.Naziv == naziv).Select(p => p.Id).FirstAsync());

    /// <summary>Multipart zahtjev s jednom datotekom, kakav salje preglednik.</summary>
    private static MultipartFormDataContent SDatotekom(string token, string naziv, byte[]? sadrzaj = null,
                                                       Dictionary<string, string>? dodatnaPolja = null)
    {
        var zahtjev = new MultipartFormDataContent
        {
            { new StringContent(token), "__RequestVerificationToken" }
        };

        foreach (var (kljuc, vrijednost) in dodatnaPolja ?? new())
            zahtjev.Add(new StringContent(vrijednost), kljuc);

        var datoteka = new ByteArrayContent(sadrzaj ?? new byte[] { 1, 2, 3, 4, 5 });
        datoteka.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        zahtjev.Add(datoteka, "datoteka", naziv);

        return zahtjev;
    }

    // ---------- pregled ----------

    [Fact]
    public async Task Vlasnik_vidi_stranicu_materijala_svog_projekta()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();
        var id = await ProjektIdAsync();

        var odgovor = await klijent.GetAsync($"/Materijali/Projekt/{id}");

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
    }

    [Fact]
    public async Task Tudi_projekt_se_na_materijalima_ponasa_kao_da_ne_postoji()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);
        var aninId = await ProjektIdAsync();

        var odgovor = await klijent.GetAsync($"/Materijali/Projekt/{aninId}");

        Assert.Equal(HttpStatusCode.NotFound, odgovor.StatusCode);
    }

    [Fact]
    public async Task Neprijavljen_korisnik_se_s_materijala_salje_na_prijavu()
    {
        var klijent = _aplikacija.StvoriKlijenta();
        var id = await ProjektIdAsync();

        var odgovor = await klijent.GetAsync($"/Materijali/Projekt/{id}");

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
        Assert.Contains("/Racun/Prijava", odgovor.Headers.Location!.ToString());
    }

    // ---------- upload datoteke ----------

    [Fact]
    public async Task Uploadana_slika_zavrsi_i_na_disku_i_u_bazi()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();
        var id = await ProjektIdAsync("Analiza prometnih podataka");

        var token = await StudentHubAplikacija.TokenAsync(klijent, $"/Materijali/Projekt/{id}");
        var odgovor = await klijent.PostAsync($"/Materijali/Projekt/{id}/Datoteka",
                                              SDatotekom(token, "dijagram.png"));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);

        var materijal = await _aplikacija.UBaziAsync(db => db.Materijali
            .Where(m => m.ProjektId == id && m.NazivDatoteke == "dijagram.png")
            .OrderByDescending(m => m.Id)
            .FirstAsync());

        Assert.Equal(TipMaterijala.Slika, materijal.Tip);

        var naDisku = Path.Combine(_aplikacija.WwwRoot,
            materijal.Url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(naDisku));
    }

    [Fact]
    public async Task Upload_nedopustenog_formata_ne_stvara_materijal()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();
        var id = await ProjektIdAsync("Web shop za rukotvorine");

        var token = await StudentHubAplikacija.TokenAsync(klijent, $"/Materijali/Projekt/{id}");
        var odgovor = await klijent.PostAsync($"/Materijali/Projekt/{id}/Datoteka",
                                              SDatotekom(token, "virus.exe"));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);   // vraca se na stranicu s porukom o gresci

        Assert.False(await _aplikacija.UBaziAsync(db =>
            db.Materijali.AnyAsync(m => m.ProjektId == id && m.NazivDatoteke == "virus.exe")));
    }

    [Fact]
    public async Task Upload_prazne_datoteke_ne_stvara_materijal()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();
        var id = await ProjektIdAsync("Web shop za rukotvorine");

        var prije = await _aplikacija.UBaziAsync(db => db.Materijali.CountAsync(m => m.ProjektId == id));

        var token = await StudentHubAplikacija.TokenAsync(klijent, $"/Materijali/Projekt/{id}");
        await klijent.PostAsync($"/Materijali/Projekt/{id}/Datoteka",
                                SDatotekom(token, "prazna.png", Array.Empty<byte>()));

        var poslije = await _aplikacija.UBaziAsync(db => db.Materijali.CountAsync(m => m.ProjektId == id));
        Assert.Equal(prije, poslije);
    }

    [Fact]
    public async Task Upload_na_tudi_projekt_ne_stvara_materijal()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);
        var aninId = await ProjektIdAsync();

        // token se uzima s Ivanove stranice, jer Aninu uopce ne smije otvoriti
        var ivanovId = await ProjektIdAsync("Mobilna aplikacija za učenje");
        var token = await StudentHubAplikacija.TokenAsync(klijent, $"/Materijali/Projekt/{ivanovId}");

        var prije = await _aplikacija.UBaziAsync(db => db.Materijali.CountAsync(m => m.ProjektId == aninId));

        await klijent.PostAsync($"/Materijali/Projekt/{aninId}/Datoteka",
                                SDatotekom(token, "podmetnuto.png"));

        var poslije = await _aplikacija.UBaziAsync(db => db.Materijali.CountAsync(m => m.ProjektId == aninId));
        Assert.Equal(prije, poslije);
    }

    // ---------- poveznice ----------

    [Fact]
    public async Task Dodana_poveznica_se_sprema_kao_repozitorij()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();
        var id = await ProjektIdAsync();

        var token = await StudentHubAplikacija.TokenAsync(klijent, $"/Materijali/Projekt/{id}");
        var odgovor = await klijent.PostAsync($"/Materijali/Projekt/{id}/Poveznica",
            StudentHubAplikacija.Obrazac(new()
            {
                ["poveznica"] = "https://github.com/tim4/studenthub",
                ["opis"] = "Izvorni kod",
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);

        var materijal = await _aplikacija.UBaziAsync(db => db.Materijali
            .Where(m => m.ProjektId == id && m.NazivDatoteke == "Izvorni kod")
            .FirstAsync());

        Assert.Equal(TipMaterijala.Repozitorij, materijal.Tip);
    }

    [Fact]
    public async Task Neispravna_poveznica_se_ne_sprema()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();
        var id = await ProjektIdAsync();

        var token = await StudentHubAplikacija.TokenAsync(klijent, $"/Materijali/Projekt/{id}");
        await klijent.PostAsync($"/Materijali/Projekt/{id}/Poveznica",
            StudentHubAplikacija.Obrazac(new()
            {
                ["poveznica"] = "github.com/bez-protokola",
                ["opis"] = "Bez protokola",
                ["__RequestVerificationToken"] = token
            }));

        Assert.False(await _aplikacija.UBaziAsync(db =>
            db.Materijali.AnyAsync(m => m.ProjektId == id && m.NazivDatoteke == "Bez protokola")));
    }

    // ---------- zamjena i brisanje ----------

    [Fact]
    public async Task Zamjena_datoteke_mijenja_url_i_brise_staru_s_diska()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();
        var id = await ProjektIdAsync("Sustav za rezervaciju dvorana");

        var token = await StudentHubAplikacija.TokenAsync(klijent, $"/Materijali/Projekt/{id}");
        await klijent.PostAsync($"/Materijali/Projekt/{id}/Datoteka", SDatotekom(token, "prva.png"));

        var prvi = await _aplikacija.UBaziAsync(db => db.Materijali
            .Where(m => m.ProjektId == id).OrderByDescending(m => m.Id).FirstAsync());
        var staraPutanja = Path.Combine(_aplikacija.WwwRoot,
            prvi.Url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

        var tokenZamjene = await StudentHubAplikacija.TokenAsync(klijent, $"/Materijali/Projekt/{id}");
        var odgovor = await klijent.PostAsync($"/Materijali/{prvi.Id}/Zamijeni",
            SDatotekom(tokenZamjene, "druga.pdf", dodatnaPolja: new() { ["projektId"] = id.ToString() }));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);

        var poslije = await _aplikacija.UBaziAsync(db =>
            db.Materijali.AsNoTracking().FirstAsync(m => m.Id == prvi.Id));

        Assert.Equal("druga.pdf", poslije.NazivDatoteke);
        Assert.Equal(TipMaterijala.Pdf, poslije.Tip);
        Assert.NotEqual(prvi.Url, poslije.Url);
        Assert.False(File.Exists(staraPutanja));   // stara datoteka je pospremljena za sobom
    }

    [Fact]
    public async Task Poveznica_se_ne_moze_zamijeniti_datotekom()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();
        var id = await ProjektIdAsync("Web shop za rukotvorine");

        var token = await StudentHubAplikacija.TokenAsync(klijent, $"/Materijali/Projekt/{id}");
        await klijent.PostAsync($"/Materijali/Projekt/{id}/Poveznica",
            StudentHubAplikacija.Obrazac(new()
            {
                ["poveznica"] = "https://example.com/repo",
                ["opis"] = "Poveznica za zamjenu",
                ["__RequestVerificationToken"] = token
            }));

        var poveznica = await _aplikacija.UBaziAsync(db => db.Materijali
            .Where(m => m.ProjektId == id && m.NazivDatoteke == "Poveznica za zamjenu").FirstAsync());

        var tokenZamjene = await StudentHubAplikacija.TokenAsync(klijent, $"/Materijali/Projekt/{id}");
        await klijent.PostAsync($"/Materijali/{poveznica.Id}/Zamijeni",
            SDatotekom(tokenZamjene, "nova.png", dodatnaPolja: new() { ["projektId"] = id.ToString() }));

        var poslije = await _aplikacija.UBaziAsync(db =>
            db.Materijali.AsNoTracking().FirstAsync(m => m.Id == poveznica.Id));

        Assert.Equal(TipMaterijala.Repozitorij, poslije.Tip);
        Assert.Equal("https://example.com/repo", poslije.Url);
    }

    [Fact]
    public async Task Brisanje_materijala_uklanja_zapis_i_datoteku()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();
        var id = await ProjektIdAsync("Analiza prometnih podataka");

        var token = await StudentHubAplikacija.TokenAsync(klijent, $"/Materijali/Projekt/{id}");
        await klijent.PostAsync($"/Materijali/Projekt/{id}/Datoteka", SDatotekom(token, "za-brisanje.png"));

        var materijal = await _aplikacija.UBaziAsync(db => db.Materijali
            .Where(m => m.ProjektId == id && m.NazivDatoteke == "za-brisanje.png").FirstAsync());
        var putanja = Path.Combine(_aplikacija.WwwRoot,
            materijal.Url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

        var tokenBrisanja = await StudentHubAplikacija.TokenAsync(klijent, $"/Materijali/Projekt/{id}");
        var odgovor = await klijent.PostAsync($"/Materijali/{materijal.Id}/Obrisi",
            StudentHubAplikacija.Obrazac(new()
            {
                ["projektId"] = id.ToString(),
                ["__RequestVerificationToken"] = tokenBrisanja
            }));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
        Assert.False(await _aplikacija.UBaziAsync(db => db.Materijali.AnyAsync(m => m.Id == materijal.Id)));
        Assert.False(File.Exists(putanja));
    }

    [Fact]
    public async Task Tudi_materijal_se_ne_moze_obrisati()
    {
        var vlasnik = await _aplikacija.PrijavljenKlijentAsync();
        var id = await ProjektIdAsync("Sustav za rezervaciju dvorana");

        var token = await StudentHubAplikacija.TokenAsync(vlasnik, $"/Materijali/Projekt/{id}");
        await vlasnik.PostAsync($"/Materijali/Projekt/{id}/Datoteka", SDatotekom(token, "anina.png"));

        var materijal = await _aplikacija.UBaziAsync(db => db.Materijali
            .Where(m => m.ProjektId == id && m.NazivDatoteke == "anina.png").FirstAsync());

        var napadac = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);
        var ivanovId = await ProjektIdAsync("Mobilna aplikacija za učenje");
        var tudiToken = await StudentHubAplikacija.TokenAsync(napadac, $"/Materijali/Projekt/{ivanovId}");

        await napadac.PostAsync($"/Materijali/{materijal.Id}/Obrisi",
            StudentHubAplikacija.Obrazac(new()
            {
                ["projektId"] = ivanovId.ToString(),
                ["__RequestVerificationToken"] = tudiToken
            }));

        Assert.True(await _aplikacija.UBaziAsync(db => db.Materijali.AnyAsync(m => m.Id == materijal.Id)));
    }
}
