using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Services;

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
        var servis = new FeedbackServis(b.Db);

        var rezultat = await servis.ObjaviAsync(b.Projekt.Id, b.Ivan.Id, "  Odlican projekt.  ", 5);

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
        var servis = new FeedbackServis(b.Db);

        var rezultat = await servis.ObjaviAsync(b.Projekt.Id, b.Ivan.Id, "Komentar", ocjena);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Feedbackovi);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Objava_OdbijaPrazanKomentar(string komentar)
    {
        using var b = new TestBaza();
        var servis = new FeedbackServis(b.Db);

        var rezultat = await servis.ObjaviAsync(b.Projekt.Id, b.Ivan.Id, komentar, 4);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Feedbackovi);
    }

    // --- jedan feedback po korisniku (TIM4-100) ---

    [Fact]
    public async Task Objava_DrugiPutIstiKorisnik_Odbijena()
    {
        using var b = new TestBaza();
        var servis = new FeedbackServis(b.Db);

        var prva = await servis.ObjaviAsync(b.Projekt.Id, b.Ivan.Id, "Prvi komentar", 5);
        var druga = await servis.ObjaviAsync(b.Projekt.Id, b.Ivan.Id, "Predomislio sam se", 2);

        Assert.True(prva.Uspjeh);
        Assert.False(druga.Uspjeh);
        Assert.Equal(1, await b.Db.Feedbackovi.CountAsync());
    }

    [Fact]
    public async Task Objava_DvaRazlicitaKorisnika_ObjeProlaze()
    {
        using var b = new TestBaza();
        var servis = new FeedbackServis(b.Db);

        Assert.True((await servis.ObjaviAsync(b.Projekt.Id, b.Ivan.Id, "Ivanov", 5)).Uspjeh);
        Assert.True((await servis.ObjaviAsync(b.Projekt.Id, b.Admin.Id, "Adminov", 3)).Uspjeh);

        Assert.Equal(2, await b.Db.Feedbackovi.CountAsync());
    }

    // --- tko smije ostaviti feedback ---

    [Fact]
    public async Task Objava_NaVlastitiProjekt_Odbijena()
    {
        using var b = new TestBaza();
        var servis = new FeedbackServis(b.Db);

        var rezultat = await servis.ObjaviAsync(b.Projekt.Id, b.Ana.Id, "Sam sebe hvalim", 5);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Feedbackovi);
    }

    [Fact]
    public async Task Objava_NaNeobjavljeniProjekt_Odbijena()
    {
        using var b = new TestBaza();
        var servis = new FeedbackServis(b.Db);

        var rezultat = await servis.ObjaviAsync(b.Skica.Id, b.Ivan.Id, "Komentar", 4);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Feedbackovi);
    }

    [Fact]
    public async Task Objava_NaObrisaniProjekt_Odbijena()
    {
        using var b = new TestBaza();
        var servis = new FeedbackServis(b.Db);

        var rezultat = await servis.ObjaviAsync(b.Obrisan.Id, b.Ivan.Id, "Komentar", 4);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Feedbackovi);
    }

    [Fact]
    public async Task Objava_NaNepostojeciProjekt_Odbijena()
    {
        using var b = new TestBaza();
        var servis = new FeedbackServis(b.Db);

        var rezultat = await servis.ObjaviAsync(9999, b.Ivan.Id, "Komentar", 4);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(b.Db.Feedbackovi);
    }

    // --- prosjek i broj ocjena (TIM4-101, TIM4-102) ---

    [Fact]
    public async Task Objava_AzuriraProsjekIBrojOcjena()
    {
        using var b = new TestBaza();
        var servis = new FeedbackServis(b.Db);

        await servis.ObjaviAsync(b.Projekt.Id, b.Ivan.Id, "Prvi", 5);

        var poslijePrvog = await b.Db.Projekti.AsNoTracking().SingleAsync(p => p.Id == b.Projekt.Id);
        Assert.Equal(1, poslijePrvog.BrojOcjena);
        Assert.Equal(5.00m, poslijePrvog.ProsjecnaOcjena);

        await servis.ObjaviAsync(b.Projekt.Id, b.Admin.Id, "Drugi", 2);

        var poslijeDrugog = await b.Db.Projekti.AsNoTracking().SingleAsync(p => p.Id == b.Projekt.Id);
        Assert.Equal(2, poslijeDrugog.BrojOcjena);
        Assert.Equal(3.50m, poslijeDrugog.ProsjecnaOcjena);   // (5 + 2) / 2
    }

    [Fact]
    public async Task Objava_KojaNijeProsla_NeMijenjaProsjek()
    {
        using var b = new TestBaza();
        var servis = new FeedbackServis(b.Db);

        await servis.ObjaviAsync(b.Projekt.Id, b.Ivan.Id, "Prvi", 4);
        await servis.ObjaviAsync(b.Projekt.Id, b.Ivan.Id, "Pokusaj ponovno", 1);   // odbijena

        var projekt = await b.Db.Projekti.AsNoTracking().SingleAsync(p => p.Id == b.Projekt.Id);
        Assert.Equal(1, projekt.BrojOcjena);
        Assert.Equal(4.00m, projekt.ProsjecnaOcjena);
    }

    [Fact]
    public async Task OsvjeziProsjek_BezIjedneOcjene_VracaNull()
    {
        using var b = new TestBaza();
        var servis = new FeedbackServis(b.Db);

        await servis.OsvjeziProsjekAsync(b.Projekt.Id);

        var projekt = await b.Db.Projekti.AsNoTracking().SingleAsync(p => p.Id == b.Projekt.Id);
        Assert.Equal(0, projekt.BrojOcjena);
        Assert.Null(projekt.ProsjecnaOcjena);
    }
}
