using Microsoft.EntityFrameworkCore;

namespace StudentHub.Tests.Integracija;

/// <summary>Integracijski testovi VjestineControllera (TIM4-204).</summary>
public class VjestineControllerIntegracijskiTesti : IClassFixture<StudentHubAplikacija>
{
    private const string Upozorenje = "ne ulazi u preporuke";

    private readonly StudentHubAplikacija _aplikacija;

    public VjestineControllerIntegracijskiTesti(StudentHubAplikacija aplikacija) => _aplikacija = aplikacija;

    private Task<int> BrojAsync(int korisnikId) =>
        _aplikacija.UBaziAsync(db => db.KorisnikVjestine.CountAsync(v => v.KorisnikId == korisnikId));

    [Fact]
    public async Task BezPrijaveVodiNaPrijavu()
    {
        var odgovor = await _aplikacija.StvoriKlijenta().GetAsync("/Vjestine");

        Assert.Contains("/Racun/Prijava", odgovor.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Spremi_DodajeIZatimUklanjaSve()
    {
        var k = await _aplikacija.NoviKorisnikAsync();
        var id = await _aplikacija.UBaziAsync(db => db.Vjestine.Select(v => v.Id).FirstAsync());
        Assert.Contains(Upozorenje, await (await k.Klijent.GetAsync("/Vjestine")).TekstAsync());

        await k.Klijent.PosaljiAsync("/Vjestine/Spremi", "/Vjestine", new() { ["odabrane"] = id.ToString() });
        Assert.Equal(1, await BrojAsync(k.Id));
        Assert.DoesNotContain(Upozorenje, await (await k.Klijent.GetAsync("/Vjestine")).TekstAsync());

        await k.Klijent.PosaljiAsync("/Vjestine/Spremi", "/Vjestine", new());
        Assert.Equal(0, await BrojAsync(k.Id));
    }

    [Fact]
    public async Task Spremi_NepoznataVjestinaSeOdbija()
    {
        var k = await _aplikacija.NoviKorisnikAsync();

        await k.Klijent.PosaljiAsync("/Vjestine/Spremi", "/Vjestine", new() { ["odabrane"] = "999999" });

        Assert.Contains("koje nema na popisu", await (await k.Klijent.GetAsync("/Vjestine")).TekstAsync());
        Assert.Equal(0, await BrojAsync(k.Id));
    }
}
