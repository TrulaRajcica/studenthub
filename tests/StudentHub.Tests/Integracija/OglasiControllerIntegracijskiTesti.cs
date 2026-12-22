using System.Net;
using Microsoft.EntityFrameworkCore;

namespace StudentHub.Tests.Integracija;

/// <summary>
/// Integracijski testovi OglasiControllera (TIM4-206, modul 3).
///
/// Bez dublera: zahtjev prolazi kroz usmjeravanje, prijavni cookie, antiforgery provjeru,
/// kontroler, OglasiPisanjeServis, sva pravila objave i pravu bazu. Uz odgovor se
/// provjerava i stanje u bazi, jer kontroler koji preusmjeri nije isto sto i oglas koji
/// je spremljen.
/// </summary>
public class OglasiControllerIntegracijskiTesti : IClassFixture<StudentHubAplikacija>
{
    private readonly StudentHubAplikacija _aplikacija;

    public OglasiControllerIntegracijskiTesti(StudentHubAplikacija aplikacija) => _aplikacija = aplikacija;

    // ---------- pomocnici ----------

    private async Task<int> StvoriProjektAsync(HttpClient vlasnik, string naziv, bool objavi = true)
    {
        var token = await StudentHubAplikacija.TokenAsync(vlasnik, "/Projekti/Novi");
        var kategorijaId = await _aplikacija.UBaziAsync(db => db.Kategorije.Select(k => k.Id).FirstAsync());

        var odgovor = await vlasnik.PostAsync("/Projekti/Novi", StudentHubAplikacija.Obrazac(new()
        {
            ["Naziv"] = naziv,
            ["Opis"] = "Projekt nastao kroz integracijski test oglasa.",
            ["KategorijaId"] = kategorijaId.ToString(),
            ["Objavi"] = objavi ? "true" : "false",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);

        return await _aplikacija.UBaziAsync(db =>
            db.Projekti.Where(p => p.Naziv == naziv).Select(p => p.Id).FirstAsync());
    }

    private Task<int> PrvaVjestinaAsync() =>
        _aplikacija.UBaziAsync(db => db.Vjestine.Select(v => v.Id).FirstAsync());

    /// <summary>Salje obrazac za novi oglas; polja se mogu nadjacati po testu.</summary>
    private static async Task<HttpResponseMessage> ObjaviAsync(
        HttpClient klijent, Dictionary<string, string> polja, string? tokenIzvor = "/Projekti/Novi")
    {
        if (tokenIzvor is not null)
            polja["__RequestVerificationToken"] = await StudentHubAplikacija.TokenAsync(klijent, tokenIzvor);

        return await klijent.PostAsync("/Oglasi/Novi", StudentHubAplikacija.Obrazac(polja));
    }

    private static Dictionary<string, string> Obrazac(int projektId, int vjestinaId, string nazivUloge) => new()
    {
        ["ProjektId"] = projektId.ToString(),
        ["NazivUloge"] = nazivUloge,
        ["Opis"] = "Uloga nastala kroz integracijski test.",
        ["BrojMjesta"] = "2",
        ["VjestinaIds"] = vjestinaId.ToString()
    };

    /// <summary>HTML se dekodira jer Razor dijakriticke znakove ispisuje kao brojcane entitete.</summary>
    private static async Task<string> TekstAsync(HttpResponseMessage odgovor) =>
        WebUtility.HtmlDecode(await odgovor.Content.ReadAsStringAsync());

    private static string Biljeg() => Guid.NewGuid().ToString("N")[..8];

    // ---------- popis oglasa projekta ----------

    [Fact]
    public async Task Projekt_bez_prijave_vodi_na_prijavu()
    {
        var gost = _aplikacija.StvoriKlijenta();

        var odgovor = await gost.GetAsync("/Oglasi/Projekt?projektId=1");

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
        Assert.Contains("/Racun/Prijava", odgovor.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Projekt_tudjeg_vlasnika_vraca_404()
    {
        var biljeg = Biljeg();
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Tudji projekt {biljeg}");

        var netkoDrugi = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);
        var odgovor = await netkoDrugi.GetAsync($"/Oglasi/Projekt?projektId={projektId}");

        Assert.Equal(HttpStatusCode.NotFound, odgovor.StatusCode);
    }

    [Fact]
    public async Task Projekt_vlasnika_prikazuje_njegov_oglas()
    {
        var biljeg = Biljeg();
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Projekt s oglasom {biljeg}");
        var vjestinaId = await PrvaVjestinaAsync();

        await ObjaviAsync(vlasnica, Obrazac(projektId, vjestinaId, $"Uloga {biljeg}"));

        var html = await TekstAsync(await vlasnica.GetAsync($"/Oglasi/Projekt?projektId={projektId}"));

        Assert.Contains($"Uloga {biljeg}", html);
    }

    // ---------- obrazac za novi oglas ----------

    [Fact]
    public async Task Novi_bez_prijave_vodi_na_prijavu()
    {
        var gost = _aplikacija.StvoriKlijenta();

        var odgovor = await gost.GetAsync("/Oglasi/Novi?projektId=1");

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
        Assert.Contains("/Racun/Prijava", odgovor.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Novi_za_tudji_projekt_vraca_404()
    {
        var biljeg = Biljeg();
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Projekt bez pristupa {biljeg}");

        var netkoDrugi = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);
        var odgovor = await netkoDrugi.GetAsync($"/Oglasi/Novi?projektId={projektId}");

        Assert.Equal(HttpStatusCode.NotFound, odgovor.StatusCode);
    }

    [Fact]
    public async Task Novi_vlasniku_vraca_obrazac_s_popisom_vjestina()
    {
        var biljeg = Biljeg();
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Projekt za obrazac {biljeg}");
        var prvaVjestina = await _aplikacija.UBaziAsync(db => db.Vjestine.Select(v => v.Naziv).FirstAsync());

        var odgovor = await vlasnica.GetAsync($"/Oglasi/Novi?projektId={projektId}");

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
        var html = await TekstAsync(odgovor);
        Assert.Contains($"Projekt za obrazac {biljeg}", html);
        Assert.Contains(prvaVjestina, html);
    }

    // ---------- objava oglasa ----------

    [Fact]
    public async Task Novi_bez_tokena_vraca_400()
    {
        var biljeg = Biljeg();
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Projekt bez tokena {biljeg}");
        var vjestinaId = await PrvaVjestinaAsync();

        var odgovor = await ObjaviAsync(vlasnica, Obrazac(projektId, vjestinaId, $"Uloga {biljeg}"),
                                        tokenIzvor: null);

        Assert.Equal(HttpStatusCode.BadRequest, odgovor.StatusCode);
    }

    [Fact]
    public async Task Novi_ispravan_oglas_sprema_ga_i_vraca_na_popis()
    {
        var biljeg = Biljeg();
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Projekt za objavu {biljeg}");
        var vjestinaId = await PrvaVjestinaAsync();

        var odgovor = await ObjaviAsync(vlasnica, Obrazac(projektId, vjestinaId, $"Uloga {biljeg}"));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
        Assert.Contains("/Oglasi/Projekt", odgovor.Headers.Location!.ToString());

        var oglas = await _aplikacija.UBaziAsync(db =>
            db.Oglasi.Include(o => o.TrazeneVjestine).SingleAsync(o => o.NazivUloge == $"Uloga {biljeg}"));

        Assert.Equal(projektId, oglas.ProjektId);
        Assert.Equal(2, oglas.BrojMjesta);
        Assert.Equal(2, oglas.BrojSlobodnihMjesta);
        Assert.Single(oglas.TrazeneVjestine);
    }

    [Fact]
    public async Task Novi_bez_naziva_uloge_vraca_obrazac_s_greskom()
    {
        var biljeg = Biljeg();
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Projekt bez naziva {biljeg}");
        var vjestinaId = await PrvaVjestinaAsync();
        var prvaVjestina = await _aplikacija.UBaziAsync(db => db.Vjestine.Select(v => v.Naziv).FirstAsync());

        var polja = Obrazac(projektId, vjestinaId, nazivUloge: "");
        var odgovor = await ObjaviAsync(vlasnica, polja);

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
        var html = await TekstAsync(odgovor);
        Assert.Contains("Naziv uloge ne smije biti prazan.", html);
        // lista vjestina ne dolazi s klijenta, pa se mora ponovno napuniti prije prikaza
        Assert.Contains(prvaVjestina, html);
        Assert.False(await _aplikacija.UBaziAsync(db => db.Oglasi.AnyAsync(o => o.ProjektId == projektId)));
    }

    [Fact]
    public async Task Novi_bez_odabrane_vjestine_vraca_gresku_pravila()
    {
        var biljeg = Biljeg();
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Projekt bez vjestina {biljeg}");

        var polja = Obrazac(projektId, vjestinaId: 0, nazivUloge: $"Uloga {biljeg}");
        polja.Remove("VjestinaIds");

        var odgovor = await ObjaviAsync(vlasnica, polja);

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
        Assert.Contains("Odaberi barem jednu traženu vještinu.", await TekstAsync(odgovor));
    }

    [Fact]
    public async Task Novi_s_nepostojecom_vjestinom_vraca_gresku_pravila()
    {
        var biljeg = Biljeg();
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Projekt s izmisljenom vjestinom {biljeg}");

        var odgovor = await ObjaviAsync(vlasnica, Obrazac(projektId, vjestinaId: 999999, $"Uloga {biljeg}"));

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
        Assert.Contains("vještina koje nema na popisu", await TekstAsync(odgovor));
        Assert.False(await _aplikacija.UBaziAsync(db => db.Oglasi.AnyAsync(o => o.ProjektId == projektId)));
    }

    [Fact]
    public async Task Novi_na_tudji_projekt_vraca_gresku_pravila()
    {
        var biljeg = Biljeg();
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Projekt pod tudjim oglasom {biljeg}");
        var vjestinaId = await PrvaVjestinaAsync();

        var netkoDrugi = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);
        var odgovor = await ObjaviAsync(netkoDrugi, Obrazac(projektId, vjestinaId, $"Uloga {biljeg}"));

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
        Assert.Contains("samo vlasnik projekta", await TekstAsync(odgovor));
        Assert.False(await _aplikacija.UBaziAsync(db => db.Oglasi.AnyAsync(o => o.ProjektId == projektId)));
    }

    [Fact]
    public async Task Novi_na_neobjavljenu_skicu_vraca_gresku_pravila()
    {
        var biljeg = Biljeg();
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Skica {biljeg}", objavi: false);
        var vjestinaId = await PrvaVjestinaAsync();

        var odgovor = await ObjaviAsync(vlasnica, Obrazac(projektId, vjestinaId, $"Uloga {biljeg}"));

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
        Assert.Contains("mora biti objavljen", await TekstAsync(odgovor));
    }

    [Fact]
    public async Task Novi_s_nemogucim_brojem_mjesta_vraca_gresku()
    {
        var biljeg = Biljeg();
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Projekt s krivim brojem {biljeg}");
        var vjestinaId = await PrvaVjestinaAsync();

        var polja = Obrazac(projektId, vjestinaId, $"Uloga {biljeg}");
        polja["BrojMjesta"] = "0";

        var odgovor = await ObjaviAsync(vlasnica, polja);

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
        Assert.Contains("Broj mjesta mora biti između", await TekstAsync(odgovor));
        Assert.False(await _aplikacija.UBaziAsync(db => db.Oglasi.AnyAsync(o => o.ProjektId == projektId)));
    }
}
