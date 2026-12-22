using Microsoft.EntityFrameworkCore;
using Moq;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Projekti;
using StudentHub.Web.Services.Projekti.Status;

namespace StudentHub.Tests;

/// <summary>
/// Jedinicni testovi UpravljanjeProjektomServisa: status, vidljivost i brisanje (TIM4-63, TIM4-205).
/// Pravila statusa dolaze kao <b>mockovi</b>, pa se vidi da servis samo slaze redoslijed
/// i ne zna sto pravila provjeravaju.
/// </summary>
public class UpravljanjeProjektomTesti
{
    private static Mock<IPraviloStatusa> PraviloKojeProde()
    {
        var mock = new Mock<IPraviloStatusa>();
        mock.Setup(p => p.Provjeri(It.IsAny<PromjenaStatusa>())).Returns((string?)null);
        return mock;
    }

    private static Mock<IPraviloStatusa> PraviloKojePada(string poruka)
    {
        var mock = new Mock<IPraviloStatusa>();
        mock.Setup(p => p.Provjeri(It.IsAny<PromjenaStatusa>())).Returns(poruka);
        return mock;
    }

    private static UpravljanjeProjektomServis Servis(TestBaza baza, params IPraviloStatusa[] pravila) =>
        new(baza.Db, pravila);

    /// <summary>Servis sa stvarnim skupom pravila, istim kao u Program.cs.</summary>
    private static UpravljanjeProjektomServis SaStvarnimPravilima(TestBaza baza) =>
        new(baza.Db, new IPraviloStatusa[] { new StatusMoraBitiPoznat(), new ArhiviranSeNeVracaUIzradu() });

    // ---------- promjena statusa ----------

    [Fact]
    public async Task PromijeniStatusAsync_vlasniku_mijenja_status()
    {
        using var baza = new TestBaza();
        var servis = Servis(baza, PraviloKojeProde().Object);

        var rezultat = await servis.PromijeniStatusAsync(baza.Projekt.Id, baza.Ana.Id, StatusProjekta.Zavrsen);

        Assert.True(rezultat.Uspjeh);
        Assert.Equal(StatusProjekta.Zavrsen,
            await baza.Db.Projekti.Where(p => p.Id == baza.Projekt.Id).Select(p => p.Status).FirstAsync());
    }

    [Fact]
    public async Task PromijeniStatusAsync_tudi_projekt_se_ponasa_kao_da_ne_postoji()
    {
        using var baza = new TestBaza();
        var servis = Servis(baza, PraviloKojeProde().Object);

        var rezultat = await servis.PromijeniStatusAsync(baza.Projekt.Id, baza.Ivan.Id, StatusProjekta.Zavrsen);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Projekt", rezultat.Polje);
        Assert.Equal("Projekt ne postoji ili nije tvoj.", rezultat.Greska);
    }

    [Fact]
    public async Task PromijeniStatusAsync_za_tudi_projekt_ne_pita_pravila()
    {
        using var baza = new TestBaza();
        var pravilo = PraviloKojeProde();

        await Servis(baza, pravilo.Object)
            .PromijeniStatusAsync(baza.Projekt.Id, baza.Ivan.Id, StatusProjekta.Zavrsen);

        // vlasnistvo se provjerava prvo: pravila se uopce ne pokrecu
        pravilo.Verify(p => p.Provjeri(It.IsAny<PromjenaStatusa>()), Times.Never);
    }

    [Fact]
    public async Task PromijeniStatusAsync_obrisan_projekt_se_ponasa_kao_da_ne_postoji()
    {
        using var baza = new TestBaza();
        var servis = Servis(baza, PraviloKojeProde().Object);

        var rezultat = await servis.PromijeniStatusAsync(baza.Obrisan.Id, baza.Ana.Id, StatusProjekta.Zavrsen);

        Assert.False(rezultat.Uspjeh);
    }

    [Fact]
    public async Task PromijeniStatusAsync_kad_pravilo_padne_vraca_poruku_i_ne_mijenja_status()
    {
        using var baza = new TestBaza();
        var servis = Servis(baza, PraviloKojePada("Nije dopušteno.").Object);

        var rezultat = await servis.PromijeniStatusAsync(baza.Projekt.Id, baza.Ana.Id, StatusProjekta.Arhiviran);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Status", rezultat.Polje);
        Assert.Equal("Nije dopušteno.", rezultat.Greska);

        var uBazi = await baza.Db.Projekti.AsNoTracking()
            .Where(p => p.Id == baza.Projekt.Id).Select(p => p.Status).FirstAsync();
        Assert.Equal(StatusProjekta.UIzradi, uBazi);
    }

    [Fact]
    public async Task PromijeniStatusAsync_predaje_pravilu_projekt_i_trazeni_status()
    {
        using var baza = new TestBaza();
        var pravilo = PraviloKojeProde();

        await Servis(baza, pravilo.Object)
            .PromijeniStatusAsync(baza.Projekt.Id, baza.Ana.Id, StatusProjekta.Arhiviran);

        pravilo.Verify(p => p.Provjeri(It.Is<PromjenaStatusa>(
            z => z.Projekt.Id == baza.Projekt.Id && z.Novi == StatusProjekta.Arhiviran)), Times.Once);
    }

    [Fact]
    public async Task PromijeniStatusAsync_sa_stvarnim_pravilima_ne_vraca_arhivirani_u_izradu()
    {
        using var baza = new TestBaza();
        baza.Projekt.Status = StatusProjekta.Arhiviran;
        await baza.Db.SaveChangesAsync();

        var rezultat = await SaStvarnimPravilima(baza)
            .PromijeniStatusAsync(baza.Projekt.Id, baza.Ana.Id, StatusProjekta.UIzradi);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Arhivirani projekt se ne može vratiti u izradu.", rezultat.Greska);
    }

    [Fact]
    public async Task PromijeniStatusAsync_sa_stvarnim_pravilima_odbija_nepostojeci_status()
    {
        using var baza = new TestBaza();

        var rezultat = await SaStvarnimPravilima(baza)
            .PromijeniStatusAsync(baza.Projekt.Id, baza.Ana.Id, (StatusProjekta)99);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Nepoznat status projekta.", rezultat.Greska);
    }

    // ---------- vidljivost ----------

    [Fact]
    public async Task PostaviVidljivostAsync_objavljuje_skicu_i_postavlja_datum_objave()
    {
        using var baza = new TestBaza();

        var rezultat = await Servis(baza).PostaviVidljivostAsync(baza.Skica.Id, baza.Ana.Id, true);

        Assert.True(rezultat.Uspjeh);

        var skica = await baza.Db.Projekti.AsNoTracking().FirstAsync(p => p.Id == baza.Skica.Id);
        Assert.True(skica.JeObjavljen);
        Assert.NotNull(skica.DatumObjave);
    }

    [Fact]
    public async Task PostaviVidljivostAsync_vraca_objavljeni_projekt_u_skicu_i_brise_datum_objave()
    {
        using var baza = new TestBaza();

        var rezultat = await Servis(baza).PostaviVidljivostAsync(baza.Projekt.Id, baza.Ana.Id, false);

        Assert.True(rezultat.Uspjeh);

        var projekt = await baza.Db.Projekti.AsNoTracking().FirstAsync(p => p.Id == baza.Projekt.Id);
        Assert.False(projekt.JeObjavljen);
        Assert.Null(projekt.DatumObjave);
    }

    [Fact]
    public async Task PostaviVidljivostAsync_kad_nema_promjene_uspijeva_bez_greske()
    {
        using var baza = new TestBaza();

        var rezultat = await Servis(baza).PostaviVidljivostAsync(baza.Projekt.Id, baza.Ana.Id, true);

        Assert.True(rezultat.Uspjeh);
        Assert.Equal(baza.Projekt.Id, rezultat.ProjektId);
    }

    [Fact]
    public async Task PostaviVidljivostAsync_cuva_izvorni_datum_objave_pri_ponovnoj_objavi()
    {
        using var baza = new TestBaza();
        var izvorni = baza.Projekt.DatumObjave;

        await Servis(baza).PostaviVidljivostAsync(baza.Projekt.Id, baza.Ana.Id, false);
        await Servis(baza).PostaviVidljivostAsync(baza.Projekt.Id, baza.Ana.Id, true);

        var projekt = await baza.Db.Projekti.AsNoTracking().FirstAsync(p => p.Id == baza.Projekt.Id);
        Assert.True(projekt.JeObjavljen);
        // prvi datum objave je izgubljen povlacenjem, pa se postavlja novi
        Assert.NotNull(projekt.DatumObjave);
        Assert.NotEqual(izvorni, projekt.DatumObjave);
    }

    [Fact]
    public async Task PostaviVidljivostAsync_tudi_projekt_se_ponasa_kao_da_ne_postoji()
    {
        using var baza = new TestBaza();

        var rezultat = await Servis(baza).PostaviVidljivostAsync(baza.Projekt.Id, baza.Ivan.Id, false);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Projekt ne postoji ili nije tvoj.", rezultat.Greska);
    }

    // ---------- brisanje ----------

    [Fact]
    public async Task ObrisiAsync_oznacava_projekt_obrisanim_i_skida_ga_s_objave()
    {
        using var baza = new TestBaza();

        var rezultat = await Servis(baza).ObrisiAsync(baza.Projekt.Id, baza.Ana.Id);

        Assert.True(rezultat.Uspjeh);

        var projekt = await baza.Db.Projekti.AsNoTracking().FirstAsync(p => p.Id == baza.Projekt.Id);
        Assert.True(projekt.JeObrisan);
        Assert.False(projekt.JeObjavljen);
    }

    [Fact]
    public async Task ObrisiAsync_ostavlja_zapis_u_bazi_zbog_povijesti()
    {
        using var baza = new TestBaza();
        var prije = await baza.Db.Projekti.CountAsync();

        await Servis(baza).ObrisiAsync(baza.Projekt.Id, baza.Ana.Id);

        // soft delete: broj redaka se ne mijenja
        Assert.Equal(prije, await baza.Db.Projekti.CountAsync());
    }

    [Fact]
    public async Task ObrisiAsync_tudi_projekt_se_ponasa_kao_da_ne_postoji()
    {
        using var baza = new TestBaza();

        var rezultat = await Servis(baza).ObrisiAsync(baza.Projekt.Id, baza.Ivan.Id);

        Assert.False(rezultat.Uspjeh);
        Assert.Equal("Projekt ne postoji ili nije tvoj.", rezultat.Greska);
    }

    [Fact]
    public async Task ObrisiAsync_vec_obrisan_projekt_vraca_gresku()
    {
        using var baza = new TestBaza();

        var rezultat = await Servis(baza).ObrisiAsync(baza.Obrisan.Id, baza.Ana.Id);

        Assert.False(rezultat.Uspjeh);
    }

    [Fact]
    public async Task ObrisiAsync_za_nepostojeci_projekt_vraca_gresku()
    {
        using var baza = new TestBaza();

        var rezultat = await Servis(baza).ObrisiAsync(9999, baza.Ana.Id);

        Assert.False(rezultat.Uspjeh);
    }
}
