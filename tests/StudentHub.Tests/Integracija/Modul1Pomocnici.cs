using System.Net;
using Microsoft.EntityFrameworkCore;

namespace StudentHub.Tests.Integracija;

/// <summary>Pomocnici za integracijske testove modula 1 (TIM4-204). Sve ide kroz prave obrasce.</summary>
internal static class Modul1Pomocnici
{
    public const string Lozinka = "Lozinka1";

    public static string Biljeg() => Guid.NewGuid().ToString("N")[..8];

    public static async Task<string> TekstAsync(this HttpResponseMessage odgovor) =>
        WebUtility.HtmlDecode(await odgovor.Content.ReadAsStringAsync());

    /// <summary>Salje obrazac s antiforgery tokenom procitanim sa stranice <paramref name="tokenSa"/>.</summary>
    public static async Task<HttpResponseMessage> PosaljiAsync(
        this HttpClient klijent, string putanja, string tokenSa, Dictionary<string, string> polja)
    {
        polja["__RequestVerificationToken"] = await StudentHubAplikacija.TokenAsync(klijent, tokenSa);
        return await klijent.PostAsync(putanja, StudentHubAplikacija.Obrazac(polja));
    }

    public static Dictionary<string, string> Registracija(string email, string prezime = "Testić", string lozinka = Lozinka) =>
        new() { ["Ime"] = "Test", ["Prezime"] = prezime, ["Email"] = email, ["Lozinka"] = lozinka };

    /// <summary>Registrira novog korisnika i vraca prijavljenog klijenta, tako testovi ne dijele stanje.</summary>
    public static async Task<(HttpClient Klijent, int Id, string Email, string Prezime)> NoviKorisnikAsync(
        this StudentHubAplikacija aplikacija)
    {
        var biljeg = Biljeg();
        var email = $"m1-{biljeg}@test.hr";
        var prezime = "P" + biljeg;

        var odgovor = await aplikacija.StvoriKlijenta()
            .PosaljiAsync("/Racun/Registracija", "/Racun/Registracija", Registracija(email, prezime));
        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);

        var id = await aplikacija.UBaziAsync(db => db.Korisnici.Where(k => k.Email == email).Select(k => k.Id).SingleAsync());
        return (await aplikacija.PrijavljenKlijentAsync(email, Lozinka), id, email, prezime);
    }
}
