using System.Net;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Racun;

namespace StudentHub.Tests.Integracija;

/// <summary>Integracijski testovi LozinkaControllera (TIM4-204).</summary>
public class LozinkaControllerIntegracijskiTesti : IClassFixture<StudentHubAplikacija>
{
    private const string Nevaljana = "Zatraži novu poveznicu";

    private readonly StudentHubAplikacija _aplikacija;

    public LozinkaControllerIntegracijskiTesti(StudentHubAplikacija aplikacija) => _aplikacija = aplikacija;

    /// <summary>Token iz e-maila ne vidimo, pa u bazu upisujemo zahtjev s poznatim tokenom.</summary>
    private async Task<string> UpisiTokenAsync(int korisnikId)
    {
        var token = Modul1Pomocnici.Biljeg();
        await _aplikacija.UBaziAsync(db =>
        {
            db.ZahtjeviZaObnovu.Add(new ZahtjevZaObnovuLozinke
            {
                KorisnikId = korisnikId, TokenHash = new SigurniGeneratorTokena().Sazmi(token),
                DatumKreiranja = DateTime.UtcNow, DatumIsteka = DateTime.UtcNow.AddHours(1)
            });
            return db.SaveChangesAsync();
        });
        return token;
    }

    private static Dictionary<string, string> Obrazac(string token, string lozinka, string potvrda) =>
        new() { ["Token"] = token, ["Lozinka"] = lozinka, ["PotvrdaLozinke"] = potvrda };

    [Theory]
    [InlineData(StudentHubAplikacija.IvanovEmail)]
    [InlineData("nepostoji@test.hr")]
    public async Task Zaboravljena_IstiOdgovorZaPostojeciINepostojeciEmail(string email)
    {
        var odgovor = await _aplikacija.StvoriKlijenta()
            .PosaljiAsync("/Lozinka/Zaboravljena", "/Lozinka/Zaboravljena", new() { ["Email"] = email });

        Assert.Equal("/Lozinka/ZahtjevPoslan", odgovor.Headers.Location!.ToString());
        var stranica = await _aplikacija.StvoriKlijenta().GetAsync("/Lozinka/ZahtjevPoslan");
        Assert.Equal(HttpStatusCode.OK, stranica.StatusCode);
    }

    [Fact]
    public async Task Zaboravljena_NeispravanEmail()
    {
        var odgovor = await _aplikacija.StvoriKlijenta()
            .PosaljiAsync("/Lozinka/Zaboravljena", "/Lozinka/Zaboravljena", new() { ["Email"] = "nije-email" });

        Assert.Contains("Unesite ispravnu e-mail adresu.", await odgovor.TekstAsync());
    }

    [Fact]
    public async Task Nova_NevaljanToken()
    {
        var odgovor = await _aplikacija.StvoriKlijenta().GetAsync("/Lozinka/Nova?token=krivo");

        Assert.Contains(Nevaljana, await odgovor.TekstAsync());
    }

    [Fact]
    public async Task Nova_MijenjaLozinkuSamoJednom()
    {
        var k = await _aplikacija.NoviKorisnikAsync();
        var token = await UpisiTokenAsync(k.Id);
        var klijent = _aplikacija.StvoriKlijenta();
        var stranica = $"/Lozinka/Nova?token={token}";
        var antiforgery = await StudentHubAplikacija.TokenAsync(klijent, stranica);

        var polja = Obrazac(token, "Druga123", "Druga123");
        polja["__RequestVerificationToken"] = antiforgery;
        var prvi = await klijent.PostAsync("/Lozinka/Nova", StudentHubAplikacija.Obrazac(polja));
        var drugi = await klijent.PostAsync("/Lozinka/Nova", StudentHubAplikacija.Obrazac(polja));

        Assert.Equal("/Racun/Prijava", prvi.Headers.Location!.ToString());
        Assert.Contains(Nevaljana, await drugi.TekstAsync());
        await _aplikacija.PrijavljenKlijentAsync(k.Email, "Druga123");   // baca ako prijava ne uspije
    }

    [Theory]
    [InlineData("Druga123", "Treca123", "Lozinke se ne podudaraju.")]
    [InlineData("kratka", "kratka", "najmanje 8 znakova")]
    public async Task Nova_LosUnosNeTrosiPoveznicu(string lozinka, string potvrda, string poruka)
    {
        var k = await _aplikacija.NoviKorisnikAsync();
        var token = await UpisiTokenAsync(k.Id);
        var klijent = _aplikacija.StvoriKlijenta();

        var odgovor = await klijent.PosaljiAsync("/Lozinka/Nova", $"/Lozinka/Nova?token={token}",
            Obrazac(token, lozinka, potvrda));

        Assert.Contains(poruka, await odgovor.TekstAsync());
        await StudentHubAplikacija.TokenAsync(klijent, $"/Lozinka/Nova?token={token}");   // obrazac se i dalje otvara
    }
}
