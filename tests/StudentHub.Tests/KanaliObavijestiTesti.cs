using StudentHub.Web.Services.Suradnja.Ponude.Obavijesti;

namespace StudentHub.Tests;

/// <summary>
/// Jedinicni testovi dnevnickog kanala i njegovog obavjestavaca (TIM4-206).
///
/// Dnevnicki par postoji da se vidi da zamjena kanala ne trazi izmjenu u ObavjestavacVlasnika
/// (Factory Method), pa ga treba i pokriti: inace je to grana dizajna koju nitko ne izvrsava.
/// Dnevnik je ovdje rucno pisan dubler, jer je ILogger sucelje cije se prosirenje tesko mockira.
/// </summary>
public class KanaliObavijestiTesti
{
    private static PorukaKanala Poruka() =>
        new("ana@algebra.hr", "Ana", "Nova ponuda za ulogu Tester", "Ivan se javio na tvoj oglas.");

    [Fact]
    public async Task DnevnikKanal_zapisuje_primatelja_i_naslov()
    {
        var dnevnik = new SnimacDnevnika<DnevnikKanal>();
        var kanal = new DnevnikKanal(dnevnik);

        await kanal.PosaljiAsync(Poruka());

        var zapis = Assert.Single(dnevnik.Zapisi);
        Assert.Contains("ana@algebra.hr", zapis);
        Assert.Contains("Nova ponuda za ulogu Tester", zapis);
        Assert.Contains("Ivan se javio na tvoj oglas.", zapis);
    }

    [Fact]
    public async Task DnevnikObavjestavac_salje_sastavljenu_obavijest_u_dnevnik()
    {
        var dnevnikKanala = new SnimacDnevnika<DnevnikKanal>();
        var obavjestavac = new DnevnikObavjestavacVlasnika(
            new SnimacDnevnika<DnevnikObavjestavacVlasnika>(), dnevnikKanala);

        await obavjestavac.ObavijestiAsync(new ObavijestVlasniku(
            DogadajPonude.Poslana, "ana@algebra.hr", "Ana", "Ivan Novak",
            "Sustav za rezervaciju dvorana", "Frontend developer", 1, "Javljam se."));

        // tekst sastavlja nadrazred; podrazred je samo odabrao drugi kanal
        var zapis = Assert.Single(dnevnikKanala.Zapisi);
        Assert.Contains("Ivan Novak", zapis);
        Assert.Contains("Frontend developer", zapis);
        Assert.Contains("Javljam se.", zapis);
    }

    [Fact]
    public async Task DnevnikObavjestavac_za_povucenu_ponudu_javlja_povlacenje()
    {
        var dnevnikKanala = new SnimacDnevnika<DnevnikKanal>();
        var obavjestavac = new DnevnikObavjestavacVlasnika(
            new SnimacDnevnika<DnevnikObavjestavacVlasnika>(), dnevnikKanala);

        await obavjestavac.ObavijestiAsync(new ObavijestVlasniku(
            DogadajPonude.Povucena, "ana@algebra.hr", "Ana", "Ivan Novak",
            "Sustav za rezervaciju dvorana", "Frontend developer", 1, null));

        Assert.Contains("Povučena ponuda", Assert.Single(dnevnikKanala.Zapisi));
    }
}
