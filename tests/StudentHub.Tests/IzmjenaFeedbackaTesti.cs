using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Services.Feedback;

namespace StudentHub.Tests;

/// <summary>
/// TIM4-144: uredivanje i brisanje vlastitog komentara.
/// Kriteriji prihvacanja: samo autor smije, brisanje je soft delete, a nakon izmjene
/// ocjene ili brisanja prosjek projekta se racuna ponovno.
/// </summary>
public class IzmjenaFeedbackaTesti
{
    // --- uredivanje ---

    [Fact]
    public async Task Izmjena_Autorova_MijenjaTekstOcjenuIDatum()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Prva verzija", 2), b.Ivan.Id);
        var id = await b.ZadnjiFeedbackIdAsync();

        var rezultat = await pisanje.IzmijeniAsync(id, b.Ivan.Id, "  Druga verzija  ", 5);

        Assert.True(rezultat.Uspjeh);

        var feedback = await b.Db.Feedbackovi.AsNoTracking().SingleAsync(f => f.Id == id);
        Assert.Equal("Druga verzija", feedback.Komentar);   // razmaci se obrezuju
        Assert.Equal(5, feedback.Ocjena);
        Assert.NotNull(feedback.DatumAzuriranja);
    }

    [Fact]
    public async Task Izmjena_PonovnoRacunaProsjek()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Ivanov", 2), b.Ivan.Id);
        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Adminov", 4), b.Admin.Id);

        var prije = await b.Db.Projekti.AsNoTracking().SingleAsync(p => p.Id == b.Projekt.Id);
        Assert.Equal(3.00m, prije.ProsjecnaOcjena);        // (2 + 4) / 2

        var id = await b.Db.Feedbackovi.Where(f => f.AutorId == b.Ivan.Id).Select(f => f.Id).SingleAsync();
        await pisanje.IzmijeniAsync(id, b.Ivan.Id, "Ivanov, popravljeno", 5);

        var poslije = await b.Db.Projekti.AsNoTracking().SingleAsync(p => p.Id == b.Projekt.Id);
        Assert.Equal(4.50m, poslije.ProsjecnaOcjena);      // (5 + 4) / 2
        Assert.Equal(2, poslije.BrojOcjena);
    }

    [Fact]
    public async Task Izmjena_TudegKomentara_Odbijena()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Ivanov komentar", 4), b.Ivan.Id);
        var id = await b.ZadnjiFeedbackIdAsync();

        var rezultat = await pisanje.IzmijeniAsync(id, b.Admin.Id, "Admin se upleo", 1);

        Assert.False(rezultat.Uspjeh);

        var feedback = await b.Db.Feedbackovi.AsNoTracking().SingleAsync(f => f.Id == id);
        Assert.Equal("Ivanov komentar", feedback.Komentar);
        Assert.Equal(4, feedback.Ocjena);
    }

    [Theory]
    [InlineData("", 4)]
    [InlineData("   ", 4)]
    [InlineData("Valjan tekst", 0)]
    [InlineData("Valjan tekst", 6)]
    public async Task Izmjena_NevaljanSadrzaj_Odbijena(string komentar, int ocjena)
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Izvorni", 3), b.Ivan.Id);
        var id = await b.ZadnjiFeedbackIdAsync();

        var rezultat = await pisanje.IzmijeniAsync(id, b.Ivan.Id, komentar, ocjena);

        Assert.False(rezultat.Uspjeh);

        var feedback = await b.Db.Feedbackovi.AsNoTracking().SingleAsync(f => f.Id == id);
        Assert.Equal("Izvorni", feedback.Komentar);
        Assert.Equal(3, feedback.Ocjena);
    }

    // --- brisanje ---

    [Fact]
    public async Task Brisanje_JeSoftDelete_ZapisOstajeUBazi()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Komentar", 4), b.Ivan.Id);
        var id = await b.ZadnjiFeedbackIdAsync();

        var rezultat = await pisanje.ObrisiAsync(id, b.Ivan.Id);

        Assert.True(rezultat.Uspjeh);

        var feedback = await b.Db.Feedbackovi.AsNoTracking().SingleAsync(f => f.Id == id);
        Assert.True(feedback.JeObrisan);
        Assert.NotNull(feedback.DatumBrisanja);
        Assert.Equal("Komentar", feedback.Komentar);   // tekst se ne brise
    }

    [Fact]
    public async Task Brisanje_TudegKomentara_Odbijeno()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Ivanov", 4), b.Ivan.Id);
        var id = await b.ZadnjiFeedbackIdAsync();

        var rezultat = await pisanje.ObrisiAsync(id, b.Admin.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.False((await b.Db.Feedbackovi.AsNoTracking().SingleAsync(f => f.Id == id)).JeObrisan);
    }

    [Fact]
    public async Task Brisanje_DvaPuta_DrugiPutOdbijeno()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Komentar", 4), b.Ivan.Id);
        var id = await b.ZadnjiFeedbackIdAsync();

        Assert.True((await pisanje.ObrisiAsync(id, b.Ivan.Id)).Uspjeh);
        Assert.False((await pisanje.ObrisiAsync(id, b.Ivan.Id)).Uspjeh);
    }

    [Fact]
    public async Task Izmjena_ObrisanogKomentara_Odbijena()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Komentar", 4), b.Ivan.Id);
        var id = await b.ZadnjiFeedbackIdAsync();
        await pisanje.ObrisiAsync(id, b.Ivan.Id);

        var rezultat = await pisanje.IzmijeniAsync(id, b.Ivan.Id, "Pokusaj ozivljavanja", 5);

        Assert.False(rezultat.Uspjeh);
    }

    // --- posljedice brisanja na prikaz i prosjek (kriterij TIM4-187) ---

    [Fact]
    public async Task Brisanje_IzbacujeKomentarIzPrikaza()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Ostaje", 5), b.Ivan.Id);
        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Nestaje", 1), b.Admin.Id);

        var id = await b.Db.Feedbackovi.Where(f => f.AutorId == b.Admin.Id).Select(f => f.Id).SingleAsync();
        await pisanje.ObrisiAsync(id, b.Admin.Id);

        var vm = await citanje.DohvatiZaProjektAsync(b.Projekt.Id, null, null);

        Assert.NotNull(vm);
        Assert.Single(vm.Komentari);
        Assert.Equal("Ostaje", vm.Komentari[0].Komentar);
        Assert.Equal(1, vm.UkupnoKomentara);
    }

    [Fact]
    public async Task Brisanje_IzbacujeOcjenuIzProsjeka()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Petica", 5), b.Ivan.Id);
        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Jedinica", 1), b.Admin.Id);

        var id = await b.Db.Feedbackovi.Where(f => f.AutorId == b.Admin.Id).Select(f => f.Id).SingleAsync();
        await pisanje.ObrisiAsync(id, b.Admin.Id);

        var projekt = await b.Db.Projekti.AsNoTracking().SingleAsync(p => p.Id == b.Projekt.Id);
        Assert.Equal(1, projekt.BrojOcjena);
        Assert.Equal(5.00m, projekt.ProsjecnaOcjena);
    }

    [Fact]
    public async Task Brisanje_ZadnjeOcjene_VracaProsjekNaNull()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Jedini", 4), b.Ivan.Id);
        var id = await b.ZadnjiFeedbackIdAsync();

        await pisanje.ObrisiAsync(id, b.Ivan.Id);

        var projekt = await b.Db.Projekti.AsNoTracking().SingleAsync(p => p.Id == b.Projekt.Id);
        Assert.Equal(0, projekt.BrojOcjena);
        Assert.Null(projekt.ProsjecnaOcjena);
    }

    [Fact]
    public async Task NakonBrisanja_IstiKorisnikSmijeOstavitiNoviFeedback()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Prvi pokusaj", 2), b.Ivan.Id);
        var id = await b.ZadnjiFeedbackIdAsync();
        await pisanje.ObrisiAsync(id, b.Ivan.Id);

        // Jedinstveni indeks u bazi vrijedi samo medu neobrisanima, pa ovo mora proci.
        var rezultat = await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Novi pokusaj", 5), b.Ivan.Id);

        Assert.True(rezultat.Uspjeh);

        var projekt = await b.Db.Projekti.AsNoTracking().SingleAsync(p => p.Id == b.Projekt.Id);
        Assert.Equal(1, projekt.BrojOcjena);
        Assert.Equal(5.00m, projekt.ProsjecnaOcjena);
    }

    // --- servis ne ovisi o pravilima (DIP/OCP) ---

    [Fact]
    public async Task BezPravila_ServisRadi_IPropustaOnoStoPravilaInaceOdbijaju()
    {
        using var b = new TestBaza();

        // Isti servis, sastavljen bez ijednog pravila: tudi komentar sad prolazi.
        await b.Pisanje().ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Ivanov", 4), b.Ivan.Id);
        var id = await b.ZadnjiFeedbackIdAsync();

        var rezultat = await b.PisanjeBezPravila().IzmijeniAsync(id, b.Admin.Id, "Admin mijenja", 1);

        // Pokazuje da pravila, a ne servis, odlucuju tko smije sto -
        // servis se nije morao mijenjati da bi se ponasanje promijenilo.
        Assert.True(rezultat.Uspjeh);
    }
}
