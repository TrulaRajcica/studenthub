using System.Net;
using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Models;

namespace StudentHub.Tests.Integracija;

/// <summary>
/// Integracijski testovi ProjektiControllera (TIM4-205).
/// Bez mockova: pravi HTTP zahtjev ide kroz usmjeravanje, prijavni cookie, antiforgery
/// provjeru, kontroler, servise, pravila i bazu, a provjerava se i odgovor i stanje u bazi.
/// </summary>
public class ProjektiControllerIntegracijskiTesti : IClassFixture<StudentHubAplikacija>
{
    private readonly StudentHubAplikacija _aplikacija;

    public ProjektiControllerIntegracijskiTesti(StudentHubAplikacija aplikacija) => _aplikacija = aplikacija;

    private Task<int> ProjektIdAsync(string naziv = "Sustav za rezervaciju dvorana") =>
        _aplikacija.UBaziAsync(db => db.Projekti.Where(p => p.Naziv == naziv).Select(p => p.Id).FirstAsync());

    /// <summary>
    /// Stvara projekt kroz pravi obrazac i vraca njegov id.
    /// Test koji trajno mijenja projekt mora raditi sa svojim, a ne sa seedanim:
    /// klasa dijeli jednu bazu, pa bi inace rezultat ovisio o redoslijedu izvodenja.
    /// </summary>
    private async Task<int> StvoriProjektAsync(HttpClient klijent, string naziv, bool objavi)
    {
        var token = await StudentHubAplikacija.TokenAsync(klijent, "/Projekti/Novi");
        var kategorijaId = await _aplikacija.UBaziAsync(db => db.Kategorije.Select(k => k.Id).FirstAsync());

        var odgovor = await klijent.PostAsync("/Projekti/Novi", StudentHubAplikacija.Obrazac(new()
        {
            ["Naziv"] = naziv,
            ["Opis"] = "Projekt nastao kroz integracijski test.",
            ["KategorijaId"] = kategorijaId.ToString(),
            ["Objavi"] = objavi ? "true" : "false",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);

        return await _aplikacija.UBaziAsync(db =>
            db.Projekti.Where(p => p.Naziv == naziv).Select(p => p.Id).FirstAsync());
    }

    private Task<int> SkicaAsync(HttpClient klijent, string naziv) =>
        StvoriProjektAsync(klijent, naziv, objavi: false);

    // ---------- javni dio ----------

    [Fact]
    public async Task Popis_projekata_je_dostupan_i_neprijavljenom_korisniku()
    {
        var klijent = _aplikacija.StvoriKlijenta();

        var odgovor = await klijent.GetAsync("/Projekti");

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
        // stranica je stranicena (Projekti:PoStranici), pa se ne provjerava konkretan projekt
        // nego da popis uopce nudi poveznice na detalje
        Assert.Contains("/Projekti/Detalji/", await odgovor.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Popis_projekata_ne_prikazuje_neobjavljene()
    {
        // vlastita skica, da test ne ovisi o tome sto su drugi testovi napravili sa seedanima
        var vlasnik = await _aplikacija.PrijavljenKlijentAsync();
        var naziv = $"Skica koja se ne vidi {Guid.NewGuid():N}";
        await SkicaAsync(vlasnik, naziv);

        var html = await _aplikacija.StvoriKlijenta().GetStringAsync("/Projekti");

        Assert.DoesNotContain(naziv, html);
    }

    [Fact]
    public async Task Popis_projekata_prihvaca_i_besmislen_broj_stranice()
    {
        var klijent = _aplikacija.StvoriKlijenta();

        var odgovor = await klijent.GetAsync("/Projekti?stranica=-5");

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
    }

    [Fact]
    public async Task Detalji_objavljenog_projekta_vracaju_stranicu()
    {
        var klijent = _aplikacija.StvoriKlijenta();
        var id = await ProjektIdAsync();

        var odgovor = await klijent.GetAsync($"/Projekti/Detalji/{id}");

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
    }

    [Fact]
    public async Task Detalji_nepostojeceg_projekta_vracaju_404()
    {
        var klijent = _aplikacija.StvoriKlijenta();

        var odgovor = await klijent.GetAsync("/Projekti/Detalji/999999");

        Assert.Equal(HttpStatusCode.NotFound, odgovor.StatusCode);
    }

    [Fact]
    public async Task Detalji_povecavaju_broj_pregleda_u_bazi()
    {
        var klijent = _aplikacija.StvoriKlijenta();
        var id = await ProjektIdAsync("Analiza prometnih podataka");

        var prije = await _aplikacija.UBaziAsync(db =>
            db.Projekti.Where(p => p.Id == id).Select(p => p.BrojPregleda).FirstAsync());

        await klijent.GetAsync($"/Projekti/Detalji/{id}");

        var poslije = await _aplikacija.UBaziAsync(db =>
            db.Projekti.Where(p => p.Id == id).Select(p => p.BrojPregleda).FirstAsync());

        Assert.Equal(prije + 1, poslije);
    }

    // ---------- zasticene stranice ----------

    [Fact]
    public async Task Neprijavljen_korisnik_se_s_obrasca_za_novi_projekt_salje_na_prijavu()
    {
        var klijent = _aplikacija.StvoriKlijenta();

        var odgovor = await klijent.GetAsync("/Projekti/Novi");

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
        Assert.Contains("/Racun/Prijava", odgovor.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Neprijavljen_korisnik_ne_vidi_popis_svojih_projekata()
    {
        var klijent = _aplikacija.StvoriKlijenta();

        var odgovor = await klijent.GetAsync("/Projekti/MojiProjekti");

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
        Assert.Contains("/Racun/Prijava", odgovor.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Prijavljen_korisnik_vidi_obrazac_za_novi_projekt()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();

        var odgovor = await klijent.GetAsync("/Projekti/Novi");

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
    }

    [Fact]
    public async Task Prijavljen_korisnik_na_svojoj_stranici_vidi_samo_svoje_projekte()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();

        var html = await klijent.GetStringAsync("/Projekti/MojiProjekti");

        Assert.Contains("Sustav za rezervaciju dvorana", html);     // Anin projekt
        Assert.DoesNotContain("Mobilna aplikacija za", html);       // Ivanov projekt
    }

    // ---------- unos novog projekta ----------

    [Fact]
    public async Task Novi_projekt_s_ispravnim_podacima_zavrsava_u_bazi()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();
        var naziv = $"Integracijski projekt {Guid.NewGuid():N}";

        var token = await StudentHubAplikacija.TokenAsync(klijent, "/Projekti/Novi");
        var kategorijaId = await _aplikacija.UBaziAsync(db => db.Kategorije.Select(k => k.Id).FirstAsync());

        var odgovor = await klijent.PostAsync("/Projekti/Novi", StudentHubAplikacija.Obrazac(new()
        {
            ["Naziv"] = naziv,
            ["Opis"] = "Projekt nastao kroz integracijski test.",
            ["KategorijaId"] = kategorijaId.ToString(),
            ["Objavi"] = "false",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
        Assert.True(await _aplikacija.UBaziAsync(db => db.Projekti.AnyAsync(p => p.Naziv == naziv)));
    }

    [Fact]
    public async Task Novi_projekt_bez_naziva_vraca_obrazac_s_porukom()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();

        var token = await StudentHubAplikacija.TokenAsync(klijent, "/Projekti/Novi");
        var kategorijaId = await _aplikacija.UBaziAsync(db => db.Kategorije.Select(k => k.Id).FirstAsync());

        var odgovor = await klijent.PostAsync("/Projekti/Novi", StudentHubAplikacija.Obrazac(new()
        {
            ["Naziv"] = "",
            ["Opis"] = "Opis postoji, naziv ne.",
            ["KategorijaId"] = kategorijaId.ToString(),
            ["Objavi"] = "false",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);   // obrazac se vraca, nema preusmjeravanja
    }

    [Fact]
    public async Task Novi_projekt_bez_antiforgery_tokena_je_odbijen()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();
        var kategorijaId = await _aplikacija.UBaziAsync(db => db.Kategorije.Select(k => k.Id).FirstAsync());

        var odgovor = await klijent.PostAsync("/Projekti/Novi", StudentHubAplikacija.Obrazac(new()
        {
            ["Naziv"] = "Bez tokena",
            ["Opis"] = "Pokušaj slanja bez antiforgery tokena.",
            ["KategorijaId"] = kategorijaId.ToString(),
            ["Objavi"] = "false"
        }));

        Assert.Equal(HttpStatusCode.BadRequest, odgovor.StatusCode);
    }

    // ---------- uredivanje (TIM4-55) ----------

    [Fact]
    public async Task Vlasnik_otvara_obrazac_za_uredivanje_svog_projekta()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();
        var id = await ProjektIdAsync();

        var odgovor = await klijent.GetAsync($"/Projekti/Uredi/{id}");

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
    }

    [Fact]
    public async Task Tudi_projekt_se_na_uredivanju_ponasa_kao_da_ne_postoji()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);
        var aninId = await ProjektIdAsync();

        var odgovor = await klijent.GetAsync($"/Projekti/Uredi/{aninId}");

        Assert.Equal(HttpStatusCode.NotFound, odgovor.StatusCode);
    }

    [Fact]
    public async Task Neprijavljen_korisnik_se_s_uredivanja_salje_na_prijavu()
    {
        var klijent = _aplikacija.StvoriKlijenta();
        var id = await ProjektIdAsync();

        var odgovor = await klijent.GetAsync($"/Projekti/Uredi/{id}");

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
        Assert.Contains("/Racun/Prijava", odgovor.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Izmjena_projekta_se_sprema_i_biljezi_datum_zadnje_izmjene()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();
        var id = await ProjektIdAsync("Web shop za rukotvorine");

        var html = await klijent.GetStringAsync($"/Projekti/Uredi/{id}");
        var token = StudentHubAplikacija.TokenIzHtmla(html);
        var kategorijaId = await _aplikacija.UBaziAsync(db =>
            db.Projekti.Where(p => p.Id == id).Select(p => p.KategorijaId).FirstAsync());

        var noviOpis = $"Izmijenjeni opis {Guid.NewGuid():N}";

        var odgovor = await klijent.PostAsync("/Projekti/Uredi", StudentHubAplikacija.Obrazac(new()
        {
            ["Id"] = id.ToString(),
            ["Naziv"] = "Web shop za rukotvorine",
            ["Opis"] = noviOpis,
            ["KategorijaId"] = kategorijaId.ToString(),
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);

        var projekt = await _aplikacija.UBaziAsync(db =>
            db.Projekti.AsNoTracking().FirstAsync(p => p.Id == id));

        Assert.Equal(noviOpis, projekt.Opis);
        Assert.NotNull(projekt.DatumZadnjeIzmjene);   // Observer je odradio svoje
    }

    [Fact]
    public async Task Izmjena_na_naziv_koji_vlasnik_vec_ima_vraca_obrazac_s_greskom()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();
        var id = await ProjektIdAsync("Analiza prometnih podataka");

        var html = await klijent.GetStringAsync($"/Projekti/Uredi/{id}");
        var token = StudentHubAplikacija.TokenIzHtmla(html);
        var kategorijaId = await _aplikacija.UBaziAsync(db =>
            db.Projekti.Where(p => p.Id == id).Select(p => p.KategorijaId).FirstAsync());

        var odgovor = await klijent.PostAsync("/Projekti/Uredi", StudentHubAplikacija.Obrazac(new()
        {
            ["Id"] = id.ToString(),
            ["Naziv"] = "Sustav za rezervaciju dvorana",   // naziv drugog Aninog projekta
            ["Opis"] = "Pokušaj preuzimanja tuđeg naziva.",
            ["KategorijaId"] = kategorijaId.ToString(),
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
        // Razor kodira dijakritiku u HTML entitete, pa se trazi dio poruke bez njih
        Assert.Contains("projekt s ovim nazivom", await odgovor.Content.ReadAsStringAsync());

        var naziv = await _aplikacija.UBaziAsync(db =>
            db.Projekti.Where(p => p.Id == id).Select(p => p.Naziv).FirstAsync());
        Assert.Equal("Analiza prometnih podataka", naziv);
    }

    [Fact]
    public async Task Izmjena_na_nepostojecu_kategoriju_vraca_obrazac_s_greskom()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();
        var id = await ProjektIdAsync("Analiza prometnih podataka");

        var html = await klijent.GetStringAsync($"/Projekti/Uredi/{id}");
        var token = StudentHubAplikacija.TokenIzHtmla(html);

        var odgovor = await klijent.PostAsync("/Projekti/Uredi", StudentHubAplikacija.Obrazac(new()
        {
            ["Id"] = id.ToString(),
            ["Naziv"] = "Analiza prometnih podataka",
            ["Opis"] = "Opis ostaje isti.",
            ["KategorijaId"] = "9999",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
        Assert.Contains("Odabrana kategorija ne postoji.", await odgovor.Content.ReadAsStringAsync());
    }

    // ---------- zivotni ciklus (TIM4-63) ----------

    [Fact]
    public async Task Vlasnik_mijenja_status_svog_projekta()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();
        var id = await ProjektIdAsync("Sustav za rezervaciju dvorana");

        var token = await StudentHubAplikacija.TokenAsync(klijent, "/Projekti/MojiProjekti");

        var odgovor = await klijent.PostAsync("/Projekti/Status", StudentHubAplikacija.Obrazac(new()
        {
            ["id"] = id.ToString(),
            ["status"] = nameof(StatusProjekta.Arhiviran),
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);

        var status = await _aplikacija.UBaziAsync(db =>
            db.Projekti.Where(p => p.Id == id).Select(p => p.Status).FirstAsync());
        Assert.Equal(StatusProjekta.Arhiviran, status);
    }

    [Fact]
    public async Task Promjena_statusa_tudeg_projekta_ne_mijenja_nista()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);
        var aninId = await ProjektIdAsync("Analiza prometnih podataka");

        var prije = await _aplikacija.UBaziAsync(db =>
            db.Projekti.Where(p => p.Id == aninId).Select(p => p.Status).FirstAsync());

        var token = await StudentHubAplikacija.TokenAsync(klijent, "/Projekti/MojiProjekti");

        await klijent.PostAsync("/Projekti/Status", StudentHubAplikacija.Obrazac(new()
        {
            ["id"] = aninId.ToString(),
            ["status"] = nameof(StatusProjekta.Arhiviran),
            ["__RequestVerificationToken"] = token
        }));

        var poslije = await _aplikacija.UBaziAsync(db =>
            db.Projekti.Where(p => p.Id == aninId).Select(p => p.Status).FirstAsync());

        Assert.Equal(prije, poslije);
    }

    [Fact]
    public async Task Vlasnik_objavljuje_svoju_skicu()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);

        // vlastita skica samo za ovaj test: objavljivanje seedane skice trajno bi
        // promijenilo stanje baze koju dijeli cijela klasa i srusilo druge testove
        var id = await SkicaAsync(klijent, $"Skica za objavu {Guid.NewGuid():N}");

        var token = await StudentHubAplikacija.TokenAsync(klijent, "/Projekti/MojiProjekti");

        var odgovor = await klijent.PostAsync("/Projekti/Vidljivost", StudentHubAplikacija.Obrazac(new()
        {
            ["id"] = id.ToString(),
            ["objavljen"] = "true",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);

        var projekt = await _aplikacija.UBaziAsync(db =>
            db.Projekti.AsNoTracking().FirstAsync(p => p.Id == id));

        Assert.True(projekt.JeObjavljen);
        Assert.NotNull(projekt.DatumObjave);
    }

    [Fact]
    public async Task Obrisan_projekt_nestaje_s_javnog_popisa()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();

        // vlastiti projekt samo za ovaj test, da ne pokvari ostale
        var id = await StvoriProjektAsync(klijent, $"Projekt za brisanje {Guid.NewGuid():N}", objavi: true);

        var token = await StudentHubAplikacija.TokenAsync(klijent, "/Projekti/MojiProjekti");
        var odgovor = await klijent.PostAsync("/Projekti/Obrisi", StudentHubAplikacija.Obrazac(new()
        {
            ["id"] = id.ToString(),
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);

        // soft delete: zapis ostaje, ali projekt vise nije javno dostupan
        var projekt = await _aplikacija.UBaziAsync(db =>
            db.Projekti.AsNoTracking().FirstAsync(p => p.Id == id));
        Assert.True(projekt.JeObrisan);

        var detalji = await _aplikacija.StvoriKlijenta().GetAsync($"/Projekti/Detalji/{id}");
        Assert.Equal(HttpStatusCode.NotFound, detalji.StatusCode);
    }
}
