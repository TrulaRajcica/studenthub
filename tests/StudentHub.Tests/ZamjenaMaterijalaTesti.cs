using System.Text;
using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Projekti.Materijali;

namespace StudentHub.Tests;

/// <summary>
/// TIM4-55, TIM4-75: postojeci materijali mogu se zamijeniti ili obrisati.
/// Zamjena ide kroz IPohranaDatoteka, pa se u testu koristi lazna pohrana (DIP).
/// </summary>
public class ZamjenaMaterijalaTesti
{
    private static IMaterijaliProjekta Servis(TestBaza b, LaznaPohrana pohrana) =>
        new MaterijaliServis(b.Db, pohrana, new IPraviloDatoteke[]
        {
            new DopusteniFormati(),
            new NajvisePedesetMb()
        });

    private static Stream Sadrzaj(string tekst = "nova datoteka") =>
        new MemoryStream(Encoding.UTF8.GetBytes(tekst));

    /// <summary>Upisuje materijal izravno u bazu, bez prolaska kroz servis.</summary>
    private static DemoMaterijal DodajMaterijal(TestBaza b, Projekt projekt,
                                                TipMaterijala tip = TipMaterijala.Slika,
                                                string url = "/materijali/staro.png")
    {
        var materijal = new DemoMaterijal
        {
            ProjektId = projekt.Id,
            Tip = tip,
            Url = url,
            NazivDatoteke = "staro.png",
            Redoslijed = 1
        };

        b.Db.Materijali.Add(materijal);
        b.Db.SaveChanges();
        return materijal;
    }

    [Fact]
    public async Task Zamjena_Vlasnik_SpremaNovuIBriseStaruDatoteku()
    {
        using var b = new TestBaza();
        var pohrana = new LaznaPohrana();
        var materijal = DodajMaterijal(b, b.Projekt);

        var rezultat = await Servis(b, pohrana)
            .ZamijeniDatotekuAsync(materijal.Id, b.Ana.Id, Sadrzaj(), "novo.pdf", 1024);

        Assert.True(rezultat.Uspjeh);

        var spremljen = await b.Db.Materijali.AsNoTracking().SingleAsync(m => m.Id == materijal.Id);
        Assert.Equal("novo.pdf", spremljen.NazivDatoteke);
        Assert.Equal(TipMaterijala.Pdf, spremljen.Tip);          // tip se racuna iz novog nastavka
        Assert.Equal(1, spremljen.Redoslijed);                   // mjesto u popisu ostaje isto

        Assert.Single(pohrana.Spremljeno);
        Assert.Equal(new[] { "/materijali/staro.png" }, pohrana.Obrisano);
    }

    [Fact]
    public async Task Zamjena_TudiMaterijal_NeDiraPohranu()
    {
        using var b = new TestBaza();
        var pohrana = new LaznaPohrana();
        var materijal = DodajMaterijal(b, b.Projekt);

        var rezultat = await Servis(b, pohrana)
            .ZamijeniDatotekuAsync(materijal.Id, b.Ivan.Id, Sadrzaj(), "novo.pdf", 1024);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(pohrana.Spremljeno);
        Assert.Empty(pohrana.Obrisano);
    }

    [Fact]
    public async Task Zamjena_Poveznice_NijeDopustena()
    {
        using var b = new TestBaza();
        var pohrana = new LaznaPohrana();
        var materijal = DodajMaterijal(b, b.Projekt, TipMaterijala.Repozitorij, "https://github.com/a/b");

        var rezultat = await Servis(b, pohrana)
            .ZamijeniDatotekuAsync(materijal.Id, b.Ana.Id, Sadrzaj(), "novo.pdf", 1024);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(pohrana.Spremljeno);
    }

    [Fact]
    public async Task Zamjena_NedopustenFormat_OstavljaStaruDatoteku()
    {
        using var b = new TestBaza();
        var pohrana = new LaznaPohrana();
        var materijal = DodajMaterijal(b, b.Projekt);

        var rezultat = await Servis(b, pohrana)
            .ZamijeniDatotekuAsync(materijal.Id, b.Ana.Id, Sadrzaj(), "virus.exe", 1024);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(pohrana.Spremljeno);
        Assert.Empty(pohrana.Obrisano);

        var nepromijenjen = await b.Db.Materijali.AsNoTracking().SingleAsync(m => m.Id == materijal.Id);
        Assert.Equal("/materijali/staro.png", nepromijenjen.Url);
    }

    [Fact]
    public async Task Zamjena_PrevelikaDatoteka_VracaGresku()
    {
        using var b = new TestBaza();
        var pohrana = new LaznaPohrana();
        var materijal = DodajMaterijal(b, b.Projekt);

        var rezultat = await Servis(b, pohrana)
            .ZamijeniDatotekuAsync(materijal.Id, b.Ana.Id, Sadrzaj(), "veliko.mp4", NajvisePedesetMb.Granica + 1);

        Assert.False(rezultat.Uspjeh);
        Assert.Empty(pohrana.Spremljeno);
    }

    [Fact]
    public async Task Brisanje_TudiMaterijal_NijeDopusteno()
    {
        using var b = new TestBaza();
        var pohrana = new LaznaPohrana();
        var materijal = DodajMaterijal(b, b.Projekt);

        var rezultat = await Servis(b, pohrana).ObrisiAsync(materijal.Id, b.Ivan.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal(1, await b.Db.Materijali.CountAsync());
    }
}
