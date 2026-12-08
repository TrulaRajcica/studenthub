using StudentHub.Web.Services.Feedback;

namespace StudentHub.Tests;

/// <summary>
/// Smoke testovi prikaza feedbacka (TIM4-187): lista komentara, filtar po ocjeni,
/// prosjek uz komentare i pravila za prikaz obrasca.
/// </summary>
public class PrikazFeedbackaTesti
{
    [Fact]
    public async Task Prikaz_NepostojeciProjekt_VracaNull()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        Assert.Null(await citanje.DohvatiZaProjektAsync(9999, b.Ivan.Id, null));
    }

    // --- lista komentara (TIM4-103) ---

    [Fact]
    public async Task Prikaz_VracaKomentareNajnovijiPrvi()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Stariji", 3), b.Ivan.Id);
        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Noviji", 5), b.Admin.Id);

        var vm = await citanje.DohvatiZaProjektAsync(b.Projekt.Id, null, null);

        Assert.NotNull(vm);
        Assert.Equal(2, vm.Komentari.Count);
        Assert.Equal("Noviji", vm.Komentari[0].Komentar);
        Assert.NotNull(vm.Komentari[0].Autor);          // autor se ucitava za prikaz imena
    }

    // --- filtar po ocjeni (TIM4-104) ---

    [Fact]
    public async Task Prikaz_FiltarPoOcjeni_VracaSamoTuOcjenu()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Petica", 5), b.Ivan.Id);
        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Trojka", 3), b.Admin.Id);

        var vm = await citanje.DohvatiZaProjektAsync(b.Projekt.Id, null, 3);

        Assert.NotNull(vm);
        Assert.Single(vm.Komentari);
        Assert.Equal("Trojka", vm.Komentari[0].Komentar);
        Assert.Equal(3, vm.FiltarOcjena);
        Assert.Equal(2, vm.UkupnoKomentara);            // ukupan broj ostaje prije filtra
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task Prikaz_NevaljanFiltar_SeIgnorira(int filtar)
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Komentar", 4), b.Ivan.Id);

        var vm = await citanje.DohvatiZaProjektAsync(b.Projekt.Id, null, filtar);

        Assert.NotNull(vm);
        Assert.Null(vm.FiltarOcjena);
        Assert.Single(vm.Komentari);
    }

    // --- prosjek uz komentare (TIM4-168) ---

    [Fact]
    public async Task Prikaz_SadrziProsjekIBrojOcjena()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Prvi", 4), b.Ivan.Id);
        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Drugi", 5), b.Admin.Id);

        var vm = await citanje.DohvatiZaProjektAsync(b.Projekt.Id, null, null);

        Assert.NotNull(vm);
        Assert.Equal(2, vm.BrojOcjena);
        Assert.Equal(4.50m, vm.ProsjecnaOcjena);
    }

    // --- kada se obrazac smije prikazati ---

    [Fact]
    public async Task Prikaz_NeprijavljenKorisnik_NemaObrasca()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        var vm = await citanje.DohvatiZaProjektAsync(b.Projekt.Id, null, null);

        Assert.NotNull(vm);
        Assert.False(vm.KorisnikJePrijavljen);
        Assert.False(vm.SmijeOstaviti);
        Assert.Null(vm.Obrazac);
        Assert.NotNull(vm.RazlogBezObrasca);
    }

    [Fact]
    public async Task Prikaz_PrijavljenTudiKorisnik_ImaObrazac()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        var vm = await citanje.DohvatiZaProjektAsync(b.Projekt.Id, b.Ivan.Id, null);

        Assert.NotNull(vm);
        Assert.True(vm.SmijeOstaviti);
        Assert.NotNull(vm.Obrazac);
        Assert.Equal(b.Projekt.Id, vm.Obrazac.ProjektId);
        Assert.Null(vm.RazlogBezObrasca);
    }

    [Fact]
    public async Task Prikaz_VlasnikProjekta_NemaObrasca()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        var vm = await citanje.DohvatiZaProjektAsync(b.Projekt.Id, b.Ana.Id, null);

        Assert.NotNull(vm);
        Assert.True(vm.JeVlasnikProjekta);
        Assert.False(vm.SmijeOstaviti);
        Assert.Null(vm.Obrazac);
    }

    [Fact]
    public async Task Prikaz_KorisnikKojiJeVecOcijenio_NemaObrasca()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Vec sam ocijenio", 4), b.Ivan.Id);

        var vm = await citanje.DohvatiZaProjektAsync(b.Projekt.Id, b.Ivan.Id, null);

        Assert.NotNull(vm);
        Assert.True(vm.VecOcijenio);
        Assert.False(vm.SmijeOstaviti);
        Assert.Null(vm.Obrazac);
    }
}
