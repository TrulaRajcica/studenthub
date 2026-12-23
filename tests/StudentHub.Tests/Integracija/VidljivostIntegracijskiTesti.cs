using System.Net;
using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Models;

namespace StudentHub.Tests.Integracija;

public enum Gledatelj { Gost, Stranac, Suradnik }

/// <summary>Jedna aplikacija s vlasnikom profila, suradnikom i strancem; dijele je svi testovi klase.</summary>
public sealed class ScenaVidljivosti : IAsyncLifetime
{
    public StudentHubAplikacija Aplikacija { get; } = new();
    public HttpClient Vlasnik { get; private set; } = null!;
    public int VlasnikId { get; private set; }
    public string Email { get; private set; } = "";
    public string Prezime { get; private set; } = "";
    public string Projekt { get; } = "Projekt-" + Modul1Pomocnici.Biljeg();
    public const string Vjestina = "Sigurnost";

    private HttpClient _stranac = null!;
    private HttpClient _suradnik = null!;

    public async Task InitializeAsync()
    {
        (Vlasnik, VlasnikId, Email, Prezime) = await Aplikacija.NoviKorisnikAsync();
        (_stranac, _, _, _) = await Aplikacija.NoviKorisnikAsync();
        var suradnik = await Aplikacija.NoviKorisnikAsync();
        _suradnik = suradnik.Klijent;

        await Aplikacija.UBaziAsync(async db =>
        {
            var projekt = new Projekt
            {
                Naziv = Projekt, Opis = "Opis", VlasnikId = VlasnikId,
                KategorijaId = await db.Kategorije.Select(k => k.Id).FirstAsync(),
                JeObjavljen = true, DatumObjave = DateTime.UtcNow
            };
            db.Projekti.Add(projekt);
            db.ClanoviTima.Add(new ClanTima { Projekt = projekt, KorisnikId = suradnik.Id });
            return await db.SaveChangesAsync();
        });

        var vjestinaId = await Aplikacija.UBaziAsync(db =>
            db.Vjestine.Where(v => v.Naziv == Vjestina).Select(v => v.Id).SingleAsync());
        await Vlasnik.PosaljiAsync("/Vjestine/Spremi", "/Vjestine", new() { ["odabrane"] = vjestinaId.ToString() });
    }

    public Task DisposeAsync()
    {
        Aplikacija.Dispose();
        return Task.CompletedTask;
    }

    public HttpClient Klijent(Gledatelj g) => g switch
    {
        Gledatelj.Stranac => _stranac,
        Gledatelj.Suradnik => _suradnik,
        _ => Aplikacija.StvoriKlijenta()
    };

    public async Task PostaviAsync(
        RazinaVidljivosti profil = RazinaVidljivosti.Javno, RazinaVidljivosti email = RazinaVidljivosti.Javno,
        RazinaVidljivosti vjestine = RazinaVidljivosti.Javno, RazinaVidljivosti projekti = RazinaVidljivosti.Javno)
    {
        var odgovor = await Vlasnik.PosaljiAsync("/Privatnost", "/Privatnost", new()
        {
            ["Profil"] = profil.ToString(), ["Email"] = email.ToString(),
            ["Vjestine"] = vjestine.ToString(), ["Projekti"] = projekti.ToString()
        });
        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
    }
}

/// <summary>
/// KorisniciController i PrivatnostController (TIM4-204): svaka razina vidljivosti, za svaki dio
/// profila i svaku vrstu gledatelja.
/// </summary>
public class VidljivostIntegracijskiTesti : IClassFixture<ScenaVidljivosti>
{
    private readonly ScenaVidljivosti _s;

    public VidljivostIntegracijskiTesti(ScenaVidljivosti scena) => _s = scena;

    private Task<HttpResponseMessage> ProfilAsync(Gledatelj g) => _s.Klijent(g).GetAsync($"/Korisnici/Profil/{_s.VlasnikId}");

    // --- cijeli profil ---

    [Theory]
    [InlineData(RazinaVidljivosti.Javno, Gledatelj.Gost, HttpStatusCode.OK)]
    [InlineData(RazinaVidljivosti.Javno, Gledatelj.Stranac, HttpStatusCode.OK)]
    [InlineData(RazinaVidljivosti.Javno, Gledatelj.Suradnik, HttpStatusCode.OK)]
    [InlineData(RazinaVidljivosti.SamoPrijavljeni, Gledatelj.Gost, HttpStatusCode.Found)]
    [InlineData(RazinaVidljivosti.SamoPrijavljeni, Gledatelj.Stranac, HttpStatusCode.OK)]
    [InlineData(RazinaVidljivosti.SamoPrijavljeni, Gledatelj.Suradnik, HttpStatusCode.OK)]
    [InlineData(RazinaVidljivosti.SamoSuradnici, Gledatelj.Gost, HttpStatusCode.NotFound)]
    [InlineData(RazinaVidljivosti.SamoSuradnici, Gledatelj.Stranac, HttpStatusCode.NotFound)]
    [InlineData(RazinaVidljivosti.SamoSuradnici, Gledatelj.Suradnik, HttpStatusCode.OK)]
    [InlineData(RazinaVidljivosti.Privatno, Gledatelj.Gost, HttpStatusCode.NotFound)]
    [InlineData(RazinaVidljivosti.Privatno, Gledatelj.Stranac, HttpStatusCode.NotFound)]
    [InlineData(RazinaVidljivosti.Privatno, Gledatelj.Suradnik, HttpStatusCode.NotFound)]
    public async Task Profil_PoRazini(RazinaVidljivosti razina, Gledatelj g, HttpStatusCode ocekivano)
    {
        await _s.PostaviAsync(profil: razina);

        var odgovor = await ProfilAsync(g);

        Assert.Equal(ocekivano, odgovor.StatusCode);
        if (ocekivano == HttpStatusCode.Found)
            Assert.Contains("/Racun/Prijava", odgovor.Headers.Location!.ToString());

        // Pretraga mora slijediti isto pravilo kao i sam profil.
        var pretraga = await (await _s.Klijent(g).GetAsync($"/Korisnici?upit={_s.Prezime}")).TekstAsync();
        Assert.Equal(ocekivano == HttpStatusCode.OK, pretraga.Contains($"/Korisnici/Profil/{_s.VlasnikId}\""));
    }

    // --- dijelovi profila ---

    public static IEnumerable<object[]> Dijelovi()
    {
        foreach (var razina in Enum.GetValues<RazinaVidljivosti>())
            foreach (var g in Enum.GetValues<Gledatelj>())
            {
                var vidi = razina switch
                {
                    RazinaVidljivosti.Javno => true,
                    RazinaVidljivosti.SamoPrijavljeni => g != Gledatelj.Gost,
                    RazinaVidljivosti.SamoSuradnici => g == Gledatelj.Suradnik,
                    _ => false
                };
                yield return new object[] { razina, g, vidi };
            }
    }

    [Theory]
    [MemberData(nameof(Dijelovi))]
    public async Task Email_PoRazini(RazinaVidljivosti razina, Gledatelj g, bool vidi)
    {
        await _s.PostaviAsync(email: razina);

        var tekst = await (await ProfilAsync(g)).TekstAsync();

        Assert.Equal(vidi, tekst.Contains(_s.Email));
        Assert.Equal(!vidi, tekst.Contains("E-mail je privatan."));
    }

    [Theory]
    [MemberData(nameof(Dijelovi))]
    public async Task Vjestine_PoRazini(RazinaVidljivosti razina, Gledatelj g, bool vidi)
    {
        await _s.PostaviAsync(vjestine: razina);

        var tekst = await (await ProfilAsync(g)).TekstAsync();

        Assert.Equal(vidi, tekst.Contains(ScenaVidljivosti.Vjestina));
        Assert.Equal(!vidi, tekst.Contains("Korisnik je vještine učinio privatnima."));
    }

    [Theory]
    [MemberData(nameof(Dijelovi))]
    public async Task Projekti_PoRazini(RazinaVidljivosti razina, Gledatelj g, bool vidi)
    {
        await _s.PostaviAsync(projekti: razina);

        var tekst = await (await ProfilAsync(g)).TekstAsync();

        Assert.Equal(vidi, tekst.Contains(_s.Projekt));
        Assert.Equal(!vidi, tekst.Contains("Korisnik je projekte učinio privatnima."));
    }

    // --- rubni slucajevi ---

    [Fact]
    public async Task Vlasnik_SvojProfilPreusmjeravaNaProfil()
    {
        var odgovor = await _s.Vlasnik.GetAsync($"/Korisnici/Profil/{_s.VlasnikId}");

        Assert.Equal("/Profil", odgovor.Headers.Location!.ToString());
    }

    [Fact]
    public async Task NepostojeciKorisnikJe404()
    {
        var odgovor = await _s.Klijent(Gledatelj.Stranac).GetAsync("/Korisnici/Profil/999999");

        Assert.Equal(HttpStatusCode.NotFound, odgovor.StatusCode);
    }

    [Fact]
    public async Task Privatnost_BezPrijaveVodiNaPrijavu()
    {
        var odgovor = await _s.Klijent(Gledatelj.Gost).GetAsync("/Privatnost");

        Assert.Contains("/Racun/Prijava", odgovor.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Privatnost_SpremaSamoVlastitePostavke()
    {
        await _s.PostaviAsync(profil: RazinaVidljivosti.Privatno);

        var vlasnik = await _s.Aplikacija.UBaziAsync(db => db.Korisnici.SingleAsync(k => k.Id == _s.VlasnikId));
        var ostalih = await _s.Aplikacija.UBaziAsync(db => db.Korisnici.CountAsync(
            k => k.Id != _s.VlasnikId && k.VidljivostProfila == RazinaVidljivosti.Privatno));
        var stranica = await (await _s.Vlasnik.GetAsync("/Privatnost")).TekstAsync();

        Assert.Equal(RazinaVidljivosti.Privatno, vlasnik.VidljivostProfila);
        Assert.Equal(0, ostalih);
        Assert.Contains("selected", stranica);
    }
}
