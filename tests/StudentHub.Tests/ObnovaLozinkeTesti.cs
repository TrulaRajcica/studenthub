using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StudentHub.Web.Services.Racun;

namespace StudentHub.Tests;

/// <summary>
/// Cijeli tok obnove lozinke (TIM4-188) s lazim satom i lazim e-mailom: istek poveznice,
/// jednokratnost i neuspjelo slanje provjeravaju se bez cekanja i bez prave mreze.
/// </summary>
public class ObnovaLozinkeTesti : IDisposable
{
    private readonly TestBaza _baza = new();
    private readonly SnimacEmaila _email = new();
    private readonly RucnoVrijeme _vrijeme = new(new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero));
    private readonly SigurniGeneratorTokena _generator = new();
    private readonly BrziHash _hash = new();
    private readonly ZahtjevZaObnovuServis _zahtjev;
    private readonly NovaLozinkaServis _nova;

    public ObnovaLozinkeTesti()
    {
        var pravila = new ProvjeraLozinke(new IPraviloLozinke[]
        {
            new NajmanjeOsamZnakova(), new BarJedanBroj(), new BarJednoVelikoSlovo()
        });

        _zahtjev = new ZahtjevZaObnovuServis(
            _baza.Db, _generator, _email, _vrijeme,
            Options.Create(new ObnovaLozinkeOpcije { ValjanostMinuta = 60 }),
            NullLogger<ZahtjevZaObnovuServis>.Instance);

        _nova = new NovaLozinkaServis(_baza.Db, _generator, _hash, pravila, _vrijeme);
    }

    public void Dispose() => _baza.Dispose();

    /// <summary>Trazi obnovu i vraca token iz poveznice u poslanom e-mailu, kao sto bi ga vidio korisnik.</summary>
    private async Task<string> ZatraziTokenAsync(string email = "ana@test.hr")
    {
        var rezultat = await _zahtjev.ZatraziAsync(email, t => "https://test/Lozinka/Nova?token=" + t);
        Assert.True(rezultat.Uspjeh);

        var tekst = _email.Poslano.Last().Tijelo;
        var pocetak = tekst.IndexOf("token=", StringComparison.Ordinal) + "token=".Length;
        return new string(tekst[pocetak..].TakeWhile(c => !char.IsWhiteSpace(c)).ToArray());
    }

    [Fact]
    public async Task Zahtjev_SaljeEmailNaAdresuRacunaSPoveznicom()
    {
        await ZatraziTokenAsync();

        var poruka = Assert.Single(_email.Poslano);
        Assert.Equal("ana@test.hr", poruka.Primatelj);
        Assert.Contains("https://test/Lozinka/Nova?token=", poruka.Tijelo);
    }

    [Fact]
    public async Task Zahtjev_UBaziJeSamoSazetakTokenaNikadSamToken()
    {
        var token = await ZatraziTokenAsync();

        var zapis = await _baza.Db.ZahtjeviZaObnovu.SingleAsync();
        Assert.NotEqual(token, zapis.TokenHash);
        Assert.Equal(_generator.Sazmi(token), zapis.TokenHash);
    }

    [Fact]
    public async Task Zahtjev_NepostojeciEmailJeUspjehAliNeSaljeNista()
    {
        var rezultat = await _zahtjev.ZatraziAsync("nema@test.hr", t => t);

        Assert.True(rezultat.Uspjeh);   // isti odgovor: ne otkrivamo koji racuni postoje
        Assert.Empty(_email.Poslano);
        Assert.Empty(_baza.Db.ZahtjeviZaObnovu);
    }

    [Fact]
    public async Task Zahtjev_NeuspjeloSlanjeVracaGreskuKorisniku()
    {
        _email.BaciGresku = true;

        var rezultat = await _zahtjev.ZatraziAsync("ana@test.hr", t => t);

        Assert.False(rezultat.Uspjeh);
        Assert.False(string.IsNullOrWhiteSpace(rezultat.Greska));
    }

    [Fact]
    public async Task Zahtjev_NovaPoveznicaPonistavaStaru()
    {
        var stari = await ZatraziTokenAsync();
        var novi = await ZatraziTokenAsync();

        Assert.False(await _nova.JeValjanaAsync(stari));
        Assert.True(await _nova.JeValjanaAsync(novi));
    }

    [Fact]
    public async Task Postavljanje_MijenjaLozinkuIPoveznicaSeViseNeMozeIskoristiti()
    {
        var token = await ZatraziTokenAsync();

        var prvi = await _nova.PostaviAsync(token, "NovaLozinka1");
        var drugi = await _nova.PostaviAsync(token, "JosJednaLozinka2");

        Assert.True(prvi.Uspjeh);
        Assert.False(drugi.Uspjeh);
        var ana = await _baza.Db.Korisnici.AsNoTracking().SingleAsync(k => k.Id == _baza.Ana.Id);
        Assert.Equal("hash:NovaLozinka1", ana.LozinkaHash);
    }

    [Fact]
    public async Task Postavljanje_NakonIstekaRokaNeRadi()
    {
        var token = await ZatraziTokenAsync();

        _vrijeme.Pomakni(TimeSpan.FromMinutes(61));

        Assert.False(await _nova.JeValjanaAsync(token));
        var rezultat = await _nova.PostaviAsync(token, "NovaLozinka1");
        Assert.False(rezultat.Uspjeh);
        Assert.Null(rezultat.Polje);   // bez polja = nevaljana poveznica, ne greska u lozinci
    }

    [Fact]
    public async Task Postavljanje_PoslijeIstekaRokaLozinkaOstajeNepromijenjena()
    {
        var token = await ZatraziTokenAsync();
        _vrijeme.Pomakni(TimeSpan.FromMinutes(61));

        await _nova.PostaviAsync(token, "NovaLozinka1");

        var ana = await _baza.Db.Korisnici.AsNoTracking().SingleAsync(k => k.Id == _baza.Ana.Id);
        Assert.Equal("x", ana.LozinkaHash);
    }

    [Fact]
    public async Task Postavljanje_SlabaLozinkaNeTrosiPoveznicu()
    {
        var token = await ZatraziTokenAsync();

        var slaba = await _nova.PostaviAsync(token, "abc");
        var dobra = await _nova.PostaviAsync(token, "NovaLozinka1");

        Assert.False(slaba.Uspjeh);
        Assert.Equal("Lozinka", slaba.Polje);   // greska u lozinci, ne u poveznici
        Assert.True(dobra.Uspjeh);              // isti token i dalje vrijedi
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("pogresan-token")]
    public async Task Postavljanje_PraznIliNepoznatTokenNijeValjan(string? token)
    {
        Assert.False(await _nova.JeValjanaAsync(token));
        Assert.False((await _nova.PostaviAsync(token, "NovaLozinka1")).Uspjeh);
    }

    [Fact]
    public void Generator_TokeniSeRazlikujuISazetakJeStabilan()
    {
        var a = _generator.NoviToken();
        var b = _generator.NoviToken();

        Assert.NotEqual(a, b);
        Assert.Equal(_generator.Sazmi(a), _generator.Sazmi(a));
        Assert.Matches("^[A-Za-z0-9_-]+$", a);   // sigurno za URL
    }
}
