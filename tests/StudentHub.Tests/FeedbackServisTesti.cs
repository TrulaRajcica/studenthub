using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Services.Feedback;

namespace StudentHub.Tests;

/// <summary>
/// Smoke testovi glavnog toka iz TIM4-41 i TIM4-187: objava komentara s ocjenom,
/// pravilo jednog feedbacka po korisniku i izracun prosjeka.
/// Trazi ih Definition of Done (tocka 6: "dotnet test je zelen").
/// </summary>
public class FeedbackServisTesti
{
    // --- objava komentara (TIM4-99, TIM4-41) ---

    [Fact]
    public async Task Objava_SpremaKomentarSTocnimPodacima()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        var rezultat = await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "  Odlican projekt.  ", 5), b.Ivan.Id);

        Assert.True(rezultat.Uspjeh);
        Assert.Null(rezultat.Greska);

        var feedback = await b.Db.Feedbackovi.SingleAsync();
        Assert.Equal(b.Projekt.Id, feedback.ProjektId);
        Assert.Equal(b.Ivan.Id, feedback.AutorId);
        Assert.Equal(5, feedback.Ocjena);
        Assert.Equal("Odlican projekt.", feedback.Komentar);   // razmaci se obrezuju
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public async Task Objava_OdbijaOcjenuIzvanRaspona(int ocjena)
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        var rezultat = await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Komentar", ocjena), b.Ivan.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Feedbackovi);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Objava_OdbijaPrazanKomentar(string komentar)
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        var rezultat = await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, komentar, 4), b.Ivan.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Feedbackovi);
    }

    // --- jedan feedback po korisniku (TIM4-100) ---

    [Fact]
    public async Task Objava_DrugiPutIstiKorisnik_Odbijena()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        var prva = await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Prvi komentar", 5), b.Ivan.Id);
        var druga = await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Predomislio sam se", 2), b.Ivan.Id);

        Assert.True(prva.Uspjeh);
        Assert.False(druga.Uspjeh);
        Assert.Equal(1, await b.Db.Feedbackovi.CountAsync());
    }

    [Fact]
    public async Task Objava_DvaRazlicitaKorisnika_ObjeProlaze()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        Assert.True((await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Ivanov", 5), b.Ivan.Id)).Uspjeh);
        Assert.True((await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Adminov", 3), b.Admin.Id)).Uspjeh);

        Assert.Equal(2, await b.Db.Feedbackovi.CountAsync());
    }

    // --- tko smije ostaviti feedback ---

    [Fact]
    public async Task Objava_NaVlastitiProjekt_Odbijena()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        var rezultat = await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Sam sebe hvalim", 5), b.Ana.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Feedbackovi);
    }

    [Fact]
    public async Task Objava_NaNeobjavljeniProjekt_Odbijena()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        var rezultat = await pisanje.ObjaviAsync(new NoviFeedback(b.Skica.Id, "Komentar", 4), b.Ivan.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Feedbackovi);
    }

    [Fact]
    public async Task Objava_NaObrisaniProjekt_Odbijena()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        var rezultat = await pisanje.ObjaviAsync(new NoviFeedback(b.Obrisan.Id, "Komentar", 4), b.Ivan.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Feedbackovi);
    }

    [Fact]
    public async Task Objava_NaNepostojeciProjekt_Odbijena()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        var rezultat = await pisanje.ObjaviAsync(new NoviFeedback(9999, "Komentar", 4), b.Ivan.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Feedbackovi);
    }

    // --- prosjek i broj ocjena (TIM4-101, TIM4-102) ---

    [Fact]
    public async Task Objava_AzuriraProsjekIBrojOcjena()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Prvi", 5), b.Ivan.Id);

        var poslijePrvog = await b.Db.Projekti.AsNoTracking().SingleAsync(p => p.Id == b.Projekt.Id);
        Assert.Equal(1, poslijePrvog.BrojOcjena);
        Assert.Equal(5.00m, poslijePrvog.ProsjecnaOcjena);

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Drugi", 2), b.Admin.Id);

        var poslijeDrugog = await b.Db.Projekti.AsNoTracking().SingleAsync(p => p.Id == b.Projekt.Id);
        Assert.Equal(2, poslijeDrugog.BrojOcjena);
        Assert.Equal(3.50m, poslijeDrugog.ProsjecnaOcjena);   // (5 + 2) / 2
    }

    [Fact]
    public async Task Objava_KojaNijeProsla_NeMijenjaProsjek()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Prvi", 4), b.Ivan.Id);
        await pisanje.ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Pokusaj ponovno", 1), b.Ivan.Id);   // odbijena

        var projekt = await b.Db.Projekti.AsNoTracking().SingleAsync(p => p.Id == b.Projekt.Id);
        Assert.Equal(1, projekt.BrojOcjena);
        Assert.Equal(4.00m, projekt.ProsjecnaOcjena);
    }

    [Fact]
    public async Task OsvjeziProsjek_BezIjedneOcjene_VracaNull()
    {
        using var b = new TestBaza();
        var pisanje = b.Pisanje();
        var citanje = b.Citanje();

        await b.Prosjek().OsvjeziAsync(b.Projekt.Id);

        var projekt = await b.Db.Projekti.AsNoTracking().SingleAsync(p => p.Id == b.Projekt.Id);
        Assert.Equal(0, projekt.BrojOcjena);
        Assert.Null(projekt.ProsjecnaOcjena);
    }
}
