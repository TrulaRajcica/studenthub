using System.Net;
using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Models;

namespace StudentHub.Tests.Integracija;

/// <summary>Integracijski testovi RacunControllera (TIM4-204): registracija, prijava, odjava.</summary>
public class RacunControllerIntegracijskiTesti : IClassFixture<StudentHubAplikacija>
{
    private readonly StudentHubAplikacija _aplikacija;

    public RacunControllerIntegracijskiTesti(StudentHubAplikacija aplikacija) => _aplikacija = aplikacija;

    private Task<HttpResponseMessage> RegistrirajAsync(Dictionary<string, string> polja) =>
        _aplikacija.StvoriKlijenta().PosaljiAsync("/Racun/Registracija", "/Racun/Registracija", polja);

    private Task<HttpResponseMessage> PrijaviAsync(string email, string lozinka, string returnUrl = "") =>
        _aplikacija.StvoriKlijenta().PosaljiAsync("/Racun/Prijava", "/Racun/Prijava",
            new() { ["Email"] = email, ["Lozinka"] = lozinka, ["ReturnUrl"] = returnUrl });

    [Fact]
    public async Task Registracija_SpremaStudentaSHashiranomLozinkom()
    {
        var email = $"r-{Modul1Pomocnici.Biljeg()}@test.hr";

        var odgovor = await RegistrirajAsync(Modul1Pomocnici.Registracija(email));

        Assert.Equal("/Racun/RegistracijaUspjesna", odgovor.Headers.Location!.ToString());
        var k = await _aplikacija.UBaziAsync(db => db.Korisnici.SingleAsync(x => x.Email == email));
        Assert.Equal(UlogaKorisnika.Student, k.Uloga);
        Assert.NotEqual(Modul1Pomocnici.Lozinka, k.LozinkaHash);
        var stranica = await _aplikacija.StvoriKlijenta().GetAsync("/Racun/RegistracijaUspjesna");
        Assert.Equal(HttpStatusCode.OK, stranica.StatusCode);
    }

    [Fact]
    public async Task Registracija_PostojeciEmail()
    {
        var odgovor = await RegistrirajAsync(Modul1Pomocnici.Registracija(StudentHubAplikacija.AninEmail));

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
        Assert.Contains("Račun s ovom e-mail adresom već postoji.", await odgovor.TekstAsync());
    }

    [Theory]
    [InlineData("kratka", "Lozinka mora imati od 8 do 72 znakova.")]
    [InlineData("bezbrojaaa", "barem jedan broj i jedno veliko slovo")]
    [InlineData("A1šššššššššššššššššššššššššššššššššššš", "predugačka")]
    public async Task Registracija_LosaLozinkaNeStvaraRacun(string lozinka, string poruka)
    {
        var email = $"r-{Modul1Pomocnici.Biljeg()}@test.hr";

        var odgovor = await RegistrirajAsync(Modul1Pomocnici.Registracija(email, lozinka: lozinka));

        Assert.Contains(poruka, await odgovor.TekstAsync());
        Assert.False(await _aplikacija.UBaziAsync(db => db.Korisnici.AnyAsync(x => x.Email == email)));
    }

    [Theory]
    [InlineData(StudentHubAplikacija.AninEmail, "Kriva123")]
    [InlineData("nepostoji@test.hr", "Kriva123")]
    public async Task Prijava_NeuspjelaImaIstuPorukuINemaCookieja(string email, string lozinka)
    {
        var odgovor = await PrijaviAsync(email, lozinka);

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
        Assert.Contains("Neispravan e-mail ili lozinka.", await odgovor.TekstAsync());
        var kolacici = odgovor.Headers.TryGetValues("Set-Cookie", out var v) ? v : Enumerable.Empty<string>();
        Assert.DoesNotContain(kolacici, c => c.StartsWith("StudentHub.Auth="));
    }

    [Fact]
    public async Task Prijava_PraznaPolja()
    {
        var tekst = await (await PrijaviAsync("", "")).TekstAsync();

        Assert.Contains("Unesite e-mail adresu.", tekst);
        Assert.Contains("Unesite lozinku.", tekst);
    }

    [Theory]
    [InlineData("", "/Projekti")]
    [InlineData("/Profil", "/Profil")]
    [InlineData("https://zlonamjerno.example", "/Projekti")]
    public async Task Prijava_UspjehPostujeSamoLokalniReturnUrl(string returnUrl, string ocekivano)
    {
        var odgovor = await PrijaviAsync(StudentHubAplikacija.AninEmail, StudentHubAplikacija.DemoLozinka, returnUrl);

        Assert.Equal(ocekivano, odgovor.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Prijava_PrijavljenogPreusmjerava()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();

        var odgovor = await klijent.GetAsync("/Racun/Prijava");

        Assert.Equal("/Projekti", odgovor.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Odjava_PonistavaSesiju()
    {
        var klijent = await _aplikacija.PrijavljenKlijentAsync();

        var odjava = await klijent.PosaljiAsync("/Racun/Odjava", "/Profil/Uredi", new());
        var poslije = await klijent.GetAsync("/Profil");

        Assert.Equal("/", odjava.Headers.Location!.ToString());
        Assert.Contains("/Racun/Prijava", poslije.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Prijava_BezAntiforgeryTokenaSeOdbija()
    {
        var odgovor = await _aplikacija.StvoriKlijenta().PostAsync("/Racun/Prijava",
            StudentHubAplikacija.Obrazac(new() { ["Email"] = "a@test.hr", ["Lozinka"] = "x" }));

        Assert.Equal(HttpStatusCode.BadRequest, odgovor.StatusCode);
    }
}
