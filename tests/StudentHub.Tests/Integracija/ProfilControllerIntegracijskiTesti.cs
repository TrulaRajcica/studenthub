using System.Net;
using Microsoft.EntityFrameworkCore;

namespace StudentHub.Tests.Integracija;

/// <summary>Integracijski testovi ProfilControllera (TIM4-204).</summary>
public class ProfilControllerIntegracijskiTesti : IClassFixture<StudentHubAplikacija>
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];

    private readonly StudentHubAplikacija _aplikacija;

    public ProfilControllerIntegracijskiTesti(StudentHubAplikacija aplikacija) => _aplikacija = aplikacija;

    private Task<string?> SlikaUBaziAsync(int id) =>
        _aplikacija.UBaziAsync(db => db.Korisnici.Where(k => k.Id == id).Select(k => k.ProfilnaSlikaUrl).SingleAsync());

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient klijent, byte[]? sadrzaj)
    {
        var obrazac = new MultipartFormDataContent
        {
            { new StringContent(await StudentHubAplikacija.TokenAsync(klijent, "/Profil/Uredi")), "__RequestVerificationToken" }
        };
        if (sadrzaj is not null) obrazac.Add(new ByteArrayContent(sadrzaj), "slika", "a.png");
        return await klijent.PostAsync("/Profil/Slika", obrazac);
    }

    [Theory]
    [InlineData("/Profil")]
    [InlineData("/Profil/Uredi")]
    public async Task BezPrijaveVodiNaPrijavu(string putanja)
    {
        var odgovor = await _aplikacija.StvoriKlijenta().GetAsync(putanja);

        Assert.Contains("/Racun/Prijava", odgovor.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Index_PrikazujeVlastitePodatke()
    {
        var k = await _aplikacija.NoviKorisnikAsync();

        var tekst = await (await k.Klijent.GetAsync("/Profil")).TekstAsync();

        Assert.Contains(k.Prezime, tekst);
    }

    [Fact]
    public async Task Uredi_SpremaPodatke()
    {
        var k = await _aplikacija.NoviKorisnikAsync();

        var odgovor = await k.Klijent.PosaljiAsync("/Profil/Uredi", "/Profil/Uredi",
            new() { ["Ime"] = "Novo", ["Prezime"] = "Prezime", ["Biografija"] = "Volim testove." });

        Assert.Equal("/Profil", odgovor.Headers.Location!.ToString());
        var zapis = await _aplikacija.UBaziAsync(db => db.Korisnici.SingleAsync(x => x.Id == k.Id));
        Assert.Equal("Novo", zapis.Ime);
        Assert.Equal("Volim testove.", zapis.Biografija);
    }

    [Fact]
    public async Task Uredi_PraznoImeSeOdbija()
    {
        var k = await _aplikacija.NoviKorisnikAsync();

        var odgovor = await k.Klijent.PosaljiAsync("/Profil/Uredi", "/Profil/Uredi",
            new() { ["Ime"] = "", ["Prezime"] = "Prezime" });

        Assert.Contains("Unesite ime.", await odgovor.TekstAsync());
    }

    [Fact]
    public async Task Slika_UploadIUklanjanje()
    {
        var k = await _aplikacija.NoviKorisnikAsync();

        Assert.Equal(HttpStatusCode.Found, (await UploadAsync(k.Klijent, Png)).StatusCode);
        Assert.StartsWith("/profilne-slike/", await SlikaUBaziAsync(k.Id));

        await k.Klijent.PosaljiAsync("/Profil/UkloniSliku", "/Profil/Uredi", new());
        Assert.Null(await SlikaUBaziAsync(k.Id));
    }

    [Fact]
    public async Task Slika_LazniSadrzajIPrazanObrazac()
    {
        var k = await _aplikacija.NoviKorisnikAsync();

        await UploadAsync(k.Klijent, "nije slika"u8.ToArray());
        var poslijeLazne = await (await k.Klijent.GetAsync("/Profil/Uredi")).TekstAsync();
        await UploadAsync(k.Klijent, null);
        var poslijePrazne = await (await k.Klijent.GetAsync("/Profil/Uredi")).TekstAsync();

        Assert.Contains("Datoteka nije ispravna PNG ili JPG slika.", poslijeLazne);
        Assert.Contains("Odaberi sliku prije slanja.", poslijePrazne);
        Assert.Null(await SlikaUBaziAsync(k.Id));
    }
}
