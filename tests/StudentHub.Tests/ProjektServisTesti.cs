using Microsoft.EntityFrameworkCore;
using Moq;
using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Projekti;
using StudentHub.Web.Services.Projekti.Pravila;

namespace StudentHub.Tests;

/// <summary>
/// Jedinicni testovi ProjektServisa (TIM4-205).
///
/// Pravila su ovdje <b>mockovi</b> (Moq), ne prave klase: tako se vidi da servis radi
/// s bilo kojim skupom pravila i da ne zna sto pojedino pravilo provjerava (OCP, DIP).
/// Prava pravila imaju svoje testove u <see cref="PravilaProjektaTesti"/>.
/// </summary>
public class ProjektServisTesti
{
    /// <summary>Mock pravila koje uvijek prode.</summary>
    private static Mock<IPraviloProjekta> PraviloKojeProde()
    {
        var mock = new Mock<IPraviloProjekta>();
        mock.SetupGet(p => p.Polje).Returns("Naziv");
        mock.Setup(p => p.ProvjeriAsync(It.IsAny<NoviProjekt>(), It.IsAny<int>(), It.IsAny<StudentHubDbContext>()))
            .ReturnsAsync((string?)null);
        return mock;
    }

    /// <summary>Mock pravila koje uvijek pada s danom porukom.</summary>
    private static Mock<IPraviloProjekta> PraviloKojePada(string polje, string poruka)
    {
        var mock = new Mock<IPraviloProjekta>();
        mock.SetupGet(p => p.Polje).Returns(polje);
        mock.Setup(p => p.ProvjeriAsync(It.IsAny<NoviProjekt>(), It.IsAny<int>(), It.IsAny<StudentHubDbContext>()))
            .ReturnsAsync(poruka);
        return mock;
    }

    private static NoviProjekt Podaci(string naziv = "Novi projekt", string opis = "Opis projekta",
                                      int kategorijaId = 1, bool objavi = true) =>
        new(naziv, opis, kategorijaId, objavi);

    // ---------- pisanje ----------

    [Fact]
    public async Task StvoriAsync_kad_sva_pravila_produ_sprema_projekt()
    {
        using var baza = new TestBaza();
        var servis = new ProjektServis(baza.Db, new[] { PraviloKojeProde().Object });

        var rezultat = await servis.StvoriAsync(Podaci("Raspored ispita"), baza.Ana.Id);

        Assert.True(rezultat.Uspjeh);
        Assert.NotNull(rezultat.ProjektId);

        var spremljen = await baza.Db.Projekti.FindAsync(rezultat.ProjektId!.Value);
        Assert.NotNull(spremljen);
        Assert.Equal("Raspored ispita", spremljen!.Naziv);
        Assert.Equal(baza.Ana.Id, spremljen.VlasnikId);
        Assert.Equal(StatusProjekta.UIzradi, spremljen.Status);
    }

    [Fact]
    public async Task StvoriAsync_obrezuje_razmake_oko_naziva_i_opisa()
    {
        using var baza = new TestBaza();
        var servis = new ProjektServis(baza.Db, Array.Empty<IPraviloProjekta>());

        var rezultat = await servis.StvoriAsync(Podaci("   Razmaci   ", "   Opis s razmacima   "), baza.Ana.Id);

        var spremljen = await baza.Db.Projekti.FindAsync(rezultat.ProjektId!.Value);
        Assert.Equal("Razmaci", spremljen!.Naziv);
        Assert.Equal("Opis s razmacima", spremljen.Opis);
    }

    [Fact]
    public async Task StvoriAsync_s_objavom_postavlja_datum_objave()
    {
        using var baza = new TestBaza();
        var servis = new ProjektServis(baza.Db, Array.Empty<IPraviloProjekta>());

        var rezultat = await servis.StvoriAsync(Podaci(objavi: true), baza.Ana.Id);

        var spremljen = await baza.Db.Projekti.FindAsync(rezultat.ProjektId!.Value);
        Assert.True(spremljen!.JeObjavljen);
        Assert.NotNull(spremljen.DatumObjave);
    }

    [Fact]
    public async Task StvoriAsync_bez_objave_ostaje_skica_bez_datuma_objave()
    {
        using var baza = new TestBaza();
        var servis = new ProjektServis(baza.Db, Array.Empty<IPraviloProjekta>());

        var rezultat = await servis.StvoriAsync(Podaci(objavi: false), baza.Ana.Id);

        var spremljen = await baza.Db.Projekti.FindAsync(rezultat.ProjektId!.Value);
        Assert.False(spremljen!.JeObjavljen);
        Assert.Null(spremljen.DatumObjave);
    }

    [Fact]
    public async Task StvoriAsync_kad_pravilo_padne_vraca_njegovo_polje_i_poruku()
    {
        using var baza = new TestBaza();
        var servis = new ProjektServis(baza.Db,
            new[] { PraviloKojePada("KategorijaId", "Odabrana kategorija ne postoji.").Object });

        var rezultat = await servis.StvoriAsync(Podaci(), baza.Ana.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("KategorijaId", rezultat.Polje);
        Assert.Equal("Odabrana kategorija ne postoji.", rezultat.Greska);
        Assert.Null(rezultat.ProjektId);
    }

    [Fact]
    public async Task StvoriAsync_kad_pravilo_padne_ne_sprema_nista_u_bazu()
    {
        using var baza = new TestBaza();
        var prije = await baza.Db.Projekti.CountAsync();
        var servis = new ProjektServis(baza.Db, new[] { PraviloKojePada("Naziv", "Ne valja.").Object });

        await servis.StvoriAsync(Podaci(), baza.Ana.Id);

        Assert.Equal(prije, await baza.Db.Projekti.CountAsync());
    }

    [Fact]
    public async Task StvoriAsync_staje_na_prvom_pravilu_koje_padne()
    {
        using var baza = new TestBaza();

        var prvo = PraviloKojePada("Naziv", "Prva greska.");
        var drugo = PraviloKojeProde();

        var servis = new ProjektServis(baza.Db, new[] { prvo.Object, drugo.Object });
        var rezultat = await servis.StvoriAsync(Podaci(), baza.Ana.Id);

        Assert.Equal("Prva greska.", rezultat.Greska);

        // drugo pravilo se nikad ne pita: provjera prestaje na prvoj gresci
        drugo.Verify(p => p.ProvjeriAsync(It.IsAny<NoviProjekt>(), It.IsAny<int>(), It.IsAny<StudentHubDbContext>()),
                     Times.Never);
    }

    [Fact]
    public async Task StvoriAsync_svakom_pravilu_predaje_iste_podatke_i_vlasnika()
    {
        using var baza = new TestBaza();
        var pravilo = PraviloKojeProde();
        var podaci = Podaci("Provjera predaje");

        var servis = new ProjektServis(baza.Db, new[] { pravilo.Object });
        await servis.StvoriAsync(podaci, baza.Ana.Id);

        pravilo.Verify(p => p.ProvjeriAsync(podaci, baza.Ana.Id, baza.Db), Times.Once);
    }

    [Fact]
    public async Task StvoriAsync_bez_ijednog_pravila_i_dalje_radi()
    {
        using var baza = new TestBaza();
        var servis = new ProjektServis(baza.Db, Array.Empty<IPraviloProjekta>());

        var rezultat = await servis.StvoriAsync(Podaci(), baza.Ana.Id);

        Assert.True(rezultat.Uspjeh);
    }

    // ---------- citanje ----------

    [Fact]
    public async Task BrojObjavljenihAsync_broji_samo_objavljene_i_neobrisane()
    {
        using var baza = new TestBaza();
        var servis = new ProjektServis(baza.Db, Array.Empty<IPraviloProjekta>());

        // u TestBazi su tri projekta: objavljen, skica i obrisan
        Assert.Equal(1, await servis.BrojObjavljenihAsync());
    }

    [Fact]
    public async Task DohvatiJavniAsync_vraca_objavljen_projekt()
    {
        using var baza = new TestBaza();
        var servis = new ProjektServis(baza.Db, Array.Empty<IPraviloProjekta>());

        var projekt = await servis.DohvatiJavniAsync(baza.Projekt.Id);

        Assert.NotNull(projekt);
        Assert.Equal("Testni projekt", projekt!.Naziv);
    }

    [Fact]
    public async Task DohvatiJavniAsync_ne_vraca_skicu()
    {
        using var baza = new TestBaza();
        var servis = new ProjektServis(baza.Db, Array.Empty<IPraviloProjekta>());

        Assert.Null(await servis.DohvatiJavniAsync(baza.Skica.Id));
    }

    [Fact]
    public async Task DohvatiJavniAsync_ne_vraca_obrisan_projekt()
    {
        using var baza = new TestBaza();
        var servis = new ProjektServis(baza.Db, Array.Empty<IPraviloProjekta>());

        Assert.Null(await servis.DohvatiJavniAsync(baza.Obrisan.Id));
    }

    [Fact]
    public async Task DohvatiJavniAsync_za_nepostojeci_id_vraca_null()
    {
        using var baza = new TestBaza();
        var servis = new ProjektServis(baza.Db, Array.Empty<IPraviloProjekta>());

        Assert.Null(await servis.DohvatiJavniAsync(9999));
    }

    [Fact]
    public async Task DohvatiObjavljeneAsync_vraca_najnovije_prvo()
    {
        using var baza = new TestBaza();
        var kategorijaId = baza.Projekt.KategorijaId;

        baza.Db.Projekti.Add(new Projekt
        {
            Naziv = "Noviji projekt", Opis = "Opis", VlasnikId = baza.Ana.Id, KategorijaId = kategorijaId,
            JeObjavljen = true, DatumObjave = DateTime.UtcNow
        });
        await baza.Db.SaveChangesAsync();

        var servis = new ProjektServis(baza.Db, Array.Empty<IPraviloProjekta>());
        var stranica = await servis.DohvatiObjavljeneAsync(1, 10);

        Assert.Equal(2, stranica.Count);
        Assert.Equal("Noviji projekt", stranica[0].Naziv);
    }

    [Fact]
    public async Task DohvatiObjavljeneAsync_postuje_velicinu_stranice()
    {
        using var baza = new TestBaza();
        var kategorijaId = baza.Projekt.KategorijaId;

        for (var i = 0; i < 5; i++)
            baza.Db.Projekti.Add(new Projekt
            {
                Naziv = $"Projekt {i}", Opis = "Opis", VlasnikId = baza.Ana.Id, KategorijaId = kategorijaId,
                JeObjavljen = true, DatumObjave = DateTime.UtcNow.AddMinutes(-i)
            });
        await baza.Db.SaveChangesAsync();

        var servis = new ProjektServis(baza.Db, Array.Empty<IPraviloProjekta>());

        Assert.Equal(2, (await servis.DohvatiObjavljeneAsync(1, 2)).Count);
        Assert.Equal(2, (await servis.DohvatiObjavljeneAsync(2, 2)).Count);
    }

    [Fact]
    public async Task DohvatiObjavljeneAsync_druga_stranica_ne_ponavlja_prvu()
    {
        using var baza = new TestBaza();
        var kategorijaId = baza.Projekt.KategorijaId;

        for (var i = 0; i < 4; i++)
            baza.Db.Projekti.Add(new Projekt
            {
                Naziv = $"Projekt {i}", Opis = "Opis", VlasnikId = baza.Ana.Id, KategorijaId = kategorijaId,
                JeObjavljen = true, DatumObjave = DateTime.UtcNow.AddMinutes(-i)
            });
        await baza.Db.SaveChangesAsync();

        var servis = new ProjektServis(baza.Db, Array.Empty<IPraviloProjekta>());

        var prva = await servis.DohvatiObjavljeneAsync(1, 2);
        var druga = await servis.DohvatiObjavljeneAsync(2, 2);

        Assert.Empty(prva.Select(p => p.Id).Intersect(druga.Select(p => p.Id)));
    }

    [Fact]
    public async Task PovecajBrojPregledaAsync_povecava_brojac_za_jedan()
    {
        using var baza = new TestBaza();
        var servis = new ProjektServis(baza.Db, Array.Empty<IPraviloProjekta>());
        var prije = baza.Projekt.BrojPregleda;

        await servis.PovecajBrojPregledaAsync(baza.Projekt.Id);

        var poslije = await baza.Db.Projekti.AsNoTracking()
            .Where(p => p.Id == baza.Projekt.Id)
            .Select(p => p.BrojPregleda)
            .FirstAsync();

        Assert.Equal(prije + 1, poslije);
    }

    [Fact]
    public async Task PovecajBrojPregledaAsync_za_nepostojeci_projekt_ne_puca()
    {
        using var baza = new TestBaza();
        var servis = new ProjektServis(baza.Db, Array.Empty<IPraviloProjekta>());

        await servis.PovecajBrojPregledaAsync(9999);   // ne smije baciti iznimku
    }
}
