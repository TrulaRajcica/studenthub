using StudentHub.Web.Models;
using StudentHub.Web.Services.Racun;

namespace StudentHub.Tests;

/// <summary>Registracija i prijava nakon izdvajanja iz kontrolera (SRP): testira se bez HTTP-a i bez bcrypta.</summary>
public class RacunServisiTesti
{
    private static ProvjeraLozinke Pravila() => new(new IPraviloLozinke[]
    {
        new NajmanjeOsamZnakova(), new BarJedanBroj(), new BarJednoVelikoSlovo(), new NajviseSedamdesetDvaBajta()
    });

    private static PodaciRegistracije Podaci(string email = "novi@test.hr", string lozinka = "Lozinka1") =>
        new("  Marko ", " Horvat ", email, lozinka);

    [Fact]
    public async Task Registracija_SpremaKorisnikaSNormaliziranimPodacimaIUlogomStudent()
    {
        using var baza = new TestBaza();
        var servis = new RegistracijaServis(baza.Db, new BrziHash(), Pravila());

        var rezultat = await servis.RegistrirajAsync(Podaci(" Novi@Test.HR "));

        Assert.True(rezultat.Uspjeh);
        var k = baza.Db.Korisnici.Single(x => x.Email == "novi@test.hr");
        Assert.Equal("Marko", k.Ime);
        Assert.Equal("Horvat", k.Prezime);
        Assert.Equal(UlogaKorisnika.Student, k.Uloga);
        Assert.Equal("hash:Lozinka1", k.LozinkaHash);   // sprema se hash, ne lozinka
    }

    [Fact]
    public async Task Registracija_PostojeciEmailJeProblemNaPoljuEmail()
    {
        using var baza = new TestBaza();
        var servis = new RegistracijaServis(baza.Db, new BrziHash(), Pravila());

        var rezultat = await servis.RegistrirajAsync(Podaci("ANA@test.hr"));

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Email", rezultat.Polje);
    }

    [Fact]
    public async Task Registracija_SlabaLozinkaJeProblemNaPoljuLozinkaIKorisnikSeNeSprema()
    {
        using var baza = new TestBaza();
        var servis = new RegistracijaServis(baza.Db, new BrziHash(), Pravila());
        var prije = baza.Db.Korisnici.Count();

        var rezultat = await servis.RegistrirajAsync(Podaci(lozinka: "abc"));

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Lozinka", rezultat.Polje);
        Assert.Equal(prije, baza.Db.Korisnici.Count());
    }

    [Fact]
    public async Task Prijava_TocnaLozinkaVracaKorisnika()
    {
        using var baza = new TestBaza();
        baza.Ana.LozinkaHash = "hash:Tajna123";
        baza.Db.SaveChanges();
        var servis = new AutentifikacijaServis(baza.Db, new BrziHash());

        var korisnik = await servis.ProvjeriAsync(" ANA@test.hr ", "Tajna123");

        Assert.Equal(baza.Ana.Id, korisnik?.Id);
    }

    [Fact]
    public async Task Prijava_KrivaLozinkaIliNepostojeciEmailVracaNull()
    {
        using var baza = new TestBaza();
        baza.Ana.LozinkaHash = "hash:Tajna123";
        baza.Db.SaveChanges();
        var servis = new AutentifikacijaServis(baza.Db, new BrziHash());

        Assert.Null(await servis.ProvjeriAsync("ana@test.hr", "Kriva123"));
        Assert.Null(await servis.ProvjeriAsync("nema@test.hr", "Tajna123"));
    }

    [Fact]
    public async Task Prijava_HashSeProvjeravaIKadKorisnikNePostoji()
    {
        // Jednako trajanje odgovora: bez ove provjere bi se po brzini odgovora saznalo koji e-mailovi postoje.
        using var baza = new TestBaza();
        var hash = new BrziHash();
        var servis = new AutentifikacijaServis(baza.Db, hash);

        await servis.ProvjeriAsync("nema@test.hr", "Bilo123");

        Assert.Equal(1, hash.BrojProvjera);
    }
}
