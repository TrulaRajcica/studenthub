using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Feedback;
using StudentHub.Web.Services.Suradnja.Ponude;
using StudentHub.Web.Services.Suradnja.Ponude.Obavijesti;

namespace StudentHub.Tests;

/// <summary>
/// Obrambene grane servisa modula 3 (TIM4-206).
///
/// Ovo su provjere koje postoje za slucaj da neki podatak ne stigne onakav kakvim ga
/// kontroler obicno posalje. Kroz HTTP se do njih ne dolazi, pa bi bez ovih testova
/// ostale nepokrivene - a upravo one odlucuju hoce li aplikacija pasti ili pristojno
/// odbiti zahtjev.
/// </summary>
public class RubniSlucajeviServisaTesti
{
    [Fact]
    public async Task Slanje_s_nepostojecim_kandidatom_odbija_ponudu()
    {
        using var baza = new TestBaza();
        var oglas = baza.DodajOglas();
        var obavjestavac = new SnimacObavijesti();

        var rezultat = await baza.Slanje(obavjestavac).PosaljiAsync(oglas.Id, 999999, "Javljam se.");

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Korisnik ne postoji.", rezultat.Greska);
        Assert.Empty(baza.Db.Ponude);
        Assert.Empty(obavjestavac.Poslano);
    }

    [Fact]
    public async Task Slanje_bez_poruke_se_ponasa_kao_slanje_prazne_poruke()
    {
        using var baza = new TestBaza();
        var oglas = baza.DodajOglas();

        // poruka null nije ocekivana s obrasca, ali servis je ne smije pustiti dalje ni srusiti se
        var rezultat = await baza.Slanje(new SnimacObavijesti()).PosaljiAsync(oglas.Id, baza.Ivan.Id, null!);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Napiši popratnu poruku uz ponudu.", rezultat.Greska);
    }

    [Fact]
    public async Task Prosjek_za_nepostojeci_projekt_ne_puca()
    {
        using var baza = new TestBaza();
        IProsjekProjekta prosjek = baza.Prosjek();

        await prosjek.OsvjeziAsync(999999);

        Assert.Null(baza.Db.Projekti.Single(p => p.Id == baza.Projekt.Id).ProsjecnaOcjena);
    }

    [Fact]
    public async Task Kostur_obrade_kad_priprema_ne_navede_polje_vraca_prazno_polje()
    {
        using var baza = new TestBaza();
        var obrada = new PripremaBezPolja(baza.Db, new SnimacObavijesti());

        var rezultat = await obrada.ObradiAsync(new ZahtjevPonude(1, baza.Ivan.Id));

        // kostur ne smije proslijediti null u RezultatPonude: kontroler ga stavlja u ModelState
        Assert.False(rezultat.Uspjeh);
        Assert.Equal("", rezultat.Polje);
        Assert.Equal("Priprema je odbila zahtjev.", rezultat.Greska);
    }
}

/// <summary>
/// Treci podrazred obrade, napisan samo za test: priprema odbije zahtjev i ne navede polje.
/// Pravi podrazredi uvijek navedu polje, pa se do te grane kostura inace ne dolazi.
/// </summary>
internal sealed class PripremaBezPolja : ObradaPonude
{
    public PripremaBezPolja(StudentHubDbContext db, ObavjestavacVlasnika obavjestavac)
        : base(db, obavjestavac) { }

    protected override Task<PripremaPonude> PripremiAsync(ZahtjevPonude zahtjev) =>
        Task.FromResult(new PripremaPonude(null, "Priprema je odbila zahtjev.", null, null));

    protected override void PrimijeniPromjenu(Ponuda ponuda) =>
        throw new InvalidOperationException("Kostur ne smije doci do promjene kad je priprema odbila zahtjev.");
}
