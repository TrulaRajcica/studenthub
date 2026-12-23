using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using StudentHub.Web.Models;
using StudentHub.Web.Services;
using StudentHub.Web.Services.Racun;

namespace StudentHub.Tests;

/// <summary>
/// Servisi iz Services/Racun s mockiranim ovisnostima (TIM4-204). Baza je TestBaza (fake),
/// jer servisi ovise izravno o DbContextu.
/// </summary>
public class RacunServisiSDublerimaTesti
{
    private static Mock<IHashLozinke> Hash()
    {
        var hash = new Mock<IHashLozinke>();
        hash.Setup(h => h.Hash(It.IsAny<string>())).Returns("hash");
        hash.Setup(h => h.HashKojiNikomeNePripada).Returns("nitko");
        return hash;
    }

    private static Mock<IProvjeraLozinke> Pravila()
    {
        var pravila = new Mock<IProvjeraLozinke>();
        pravila.Setup(p => p.Provjeri(It.IsAny<string>())).Returns(Array.Empty<string>());
        return pravila;
    }

    [Fact]
    public async Task Registracija_IstovremeniDuplikatHvataJedinstveniIndeks()
    {
        using var b = new TestBaza();
        var hash = Hash();
        // Drugi zahtjev "upadne" izmedu provjere e-maila i spremanja.
        hash.Setup(h => h.Hash("Lozinka1")).Returns(() =>
        {
            b.Db.Korisnici.Add(new Korisnik { Ime = "Prvi", Prezime = "Brzi", Email = "trka@test.hr", LozinkaHash = "x" });
            b.Db.SaveChanges();
            return "hash";
        });

        var rezultat = await new RegistracijaServis(b.Db, hash.Object, Pravila().Object)
            .RegistrirajAsync(new PodaciRegistracije("Drugi", "Spori", "trka@test.hr", "Lozinka1"));

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Email", rezultat.Polje);
    }

    [Fact]
    public async Task Autentifikacija_NepostojeciKorisnikProvjeravaLazniHash()
    {
        using var b = new TestBaza();
        var hash = Hash();
        hash.Setup(h => h.Provjeri("tajna", "nitko")).Returns(true);

        var korisnik = await new AutentifikacijaServis(b.Db, hash.Object).ProvjeriAsync("nema@test.hr", "tajna");

        Assert.Null(korisnik);   // ni "tocna" provjera laznog hasha ne smije prijaviti nikoga
        hash.Verify(h => h.Provjeri("tajna", "nitko"), Times.Once);
    }

    [Fact]
    public async Task NovaLozinka_PoveznicaPotrosenaUMeduvremenuSeOdbija()
    {
        using var b = new TestBaza();
        var generator = new SigurniGeneratorTokena();
        b.Db.ZahtjeviZaObnovu.Add(new ZahtjevZaObnovuLozinke
        {
            KorisnikId = b.Ana.Id, TokenHash = generator.Sazmi("poznati"),
            DatumKreiranja = DateTime.UtcNow, DatumIsteka = DateTime.UtcNow.AddHours(1)
        });
        b.Db.SaveChanges();

        var pravila = Pravila();
        pravila.Setup(p => p.Provjeri("Lozinka1")).Returns(() =>
        {
            b.Db.ZahtjeviZaObnovu.ExecuteUpdate(s => s.SetProperty(z => z.DatumKoristenja, (DateTime?)DateTime.UtcNow));
            return Array.Empty<string>();
        });
        var hash = Hash();

        var rezultat = await new NovaLozinkaServis(b.Db, generator, hash.Object, pravila.Object, TimeProvider.System)
            .PostaviAsync("poznati", "Lozinka1");

        Assert.False(rezultat.Uspjeh);
        hash.Verify(h => h.Hash(It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Zahtjev_SaljeEmailKrozPosiljatelja(bool uspijeva)
    {
        using var b = new TestBaza();
        var email = new Mock<IEmailPosiljatelj>();
        if (!uspijeva)
            email.Setup(e => e.PosaljiAsync(It.IsAny<PorukaEmaila>()))
                .ThrowsAsync(new EmailNijePoslanException("ne ide"));
        var generator = new Mock<IGeneratorTokena>();
        generator.Setup(g => g.NoviToken()).Returns("t1");
        generator.Setup(g => g.Sazmi("t1")).Returns("sazetak1");
        var servis = new ZahtjevZaObnovuServis(b.Db, generator.Object, email.Object, TimeProvider.System,
            Options.Create(new ObnovaLozinkeOpcije()), NullLogger<ZahtjevZaObnovuServis>.Instance);

        var rezultat = await servis.ZatraziAsync("ana@test.hr", t => "https://x/" + t);

        Assert.Equal(uspijeva, rezultat.Uspjeh);
        email.Verify(e => e.PosaljiAsync(It.Is<PorukaEmaila>(p => p.Tijelo.Contains("https://x/t1"))), Times.Once);
    }

    [Fact]
    public void BcryptHash_PrepoznajeSvojuIOdbijaTudu()
    {
        var hash = new BcryptHashLozinke();
        var h = hash.Hash("Lozinka1");

        Assert.True(hash.Provjeri("Lozinka1", h));
        Assert.False(hash.Provjeri("Druga123", h));
        Assert.False(hash.Provjeri("Lozinka1", "demo"));   // neispravan hash nije iznimka
        Assert.False(hash.Provjeri("Lozinka1", hash.HashKojiNikomeNePripada));
    }

    // --- sesija ---

    [Fact]
    public async Task Sesija_PrijavaUpisujeClaimoveIOdjavaIhBrise()
    {
        var auth = new Mock<IAuthenticationService>();
        ClaimsPrincipal? upisan = null;
        auth.Setup(a => a.SignInAsync(It.IsAny<HttpContext>(), It.IsAny<string>(),
                It.IsAny<ClaimsPrincipal>(), It.IsAny<AuthenticationProperties>()))
            .Callback<HttpContext, string?, ClaimsPrincipal, AuthenticationProperties?>((_, _, p, _) => upisan = p)
            .Returns(Task.CompletedTask);
        var kontekst = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddSingleton(auth.Object).BuildServiceProvider()
        };
        var sesija = new CookieSesijaKorisnika(new HttpContextAccessor { HttpContext = kontekst });

        await sesija.PrijaviAsync(new Korisnik { Id = 7, Ime = "Ana", Prezime = "Marić", Email = "ana@test.hr" });
        await sesija.OdjaviAsync();

        Assert.Equal("7", upisan!.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        Assert.Equal("Student", upisan.FindFirst(ClaimTypes.Role)!.Value);
        auth.Verify(a => a.SignOutAsync(kontekst, It.IsAny<string>(), It.IsAny<AuthenticationProperties>()), Times.Once);
    }

    [Fact]
    public async Task Sesija_BezHttpZahtjevaBacaIznimku()
    {
        var sesija = new CookieSesijaKorisnika(new HttpContextAccessor { HttpContext = null });

        await Assert.ThrowsAsync<InvalidOperationException>(() => sesija.OdjaviAsync());
    }

    // --- e-mail ---

    [Fact]
    public async Task DnevnikPosiljatelj_NeBaca() =>
        await new DnevnikEmailPosiljatelj(NullLogger<DnevnikEmailPosiljatelj>.Instance)
            .PosaljiAsync(new PorukaEmaila("a@test.hr", "Predmet", "Tijelo"));

    private static SmtpEmailPosiljatelj Smtp(SmtpOpcije opcije) => new(Options.Create(opcije));

    [Fact]
    public async Task Smtp_BezPosiljateljaJeEmailNijePoslan()
    {
        var iznimka = await Assert.ThrowsAsync<EmailNijePoslanException>(() =>
            Smtp(new SmtpOpcije { Host = "127.0.0.1" }).PosaljiAsync(new PorukaEmaila("a@test.hr", "P", "T")));

        Assert.IsType<InvalidOperationException>(iznimka.InnerException);
    }

    [Theory]
    [InlineData("posiljatelj@test.hr", null)]
    [InlineData(null, "korisnik@test.hr")]
    public async Task Smtp_PredajePorukuPosluzitelju(string? posiljatelj, string? korisnik)
    {
        var slusac = new TcpListener(IPAddress.Loopback, 0);
        slusac.Start();
        var port = ((IPEndPoint)slusac.LocalEndpoint).Port;
        var primljeno = LazniPosluziteljAsync(slusac);

        await Smtp(new SmtpOpcije
        {
            Host = "127.0.0.1", Port = port, KoristiSsl = false,
            Posiljatelj = posiljatelj, Korisnik = korisnik, Lozinka = "x"
        }).PosaljiAsync(new PorukaEmaila("primatelj@test.hr", "Predmet", "Tijelo"));

        var naredbe = await primljeno;
        slusac.Stop();
        Assert.Contains(naredbe, n => n.Contains("primatelj@test.hr"));
    }

    /// <summary>Najmanji SMTP posluzitelj: potvrdi svaku naredbu i zapamti je.</summary>
    private static async Task<List<string>> LazniPosluziteljAsync(TcpListener slusac)
    {
        var naredbe = new List<string>();
        using var klijent = await slusac.AcceptTcpClientAsync();
        using var tok = klijent.GetStream();
        using var citac = new StreamReader(tok);
        using var pisac = new StreamWriter(tok) { NewLine = "\r\n", AutoFlush = true };

        await pisac.WriteLineAsync("220 test");
        while (await citac.ReadLineAsync() is { } red)
        {
            naredbe.Add(red);
            if (red.StartsWith("DATA", StringComparison.OrdinalIgnoreCase))
            {
                await pisac.WriteLineAsync("354 posalji");
                while (await citac.ReadLineAsync() is { } dio && dio != ".") { }
                await pisac.WriteLineAsync("250 ok");
            }
            else if (red.StartsWith("QUIT", StringComparison.OrdinalIgnoreCase))
            {
                await pisac.WriteLineAsync("221 bok");
                break;
            }
            else await pisac.WriteLineAsync("250 ok");
        }
        return naredbe;
    }
}
