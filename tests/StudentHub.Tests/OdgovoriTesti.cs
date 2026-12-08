using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Services.Feedback;
using StudentHub.Web.Services.Feedback.Obavijesti;
using StudentHub.Web.Services.Feedback.Pravila;

namespace StudentHub.Tests;

/// <summary>
/// Obavijest koja nista ne salje nego pamti sto bi poslala.
/// Moze zamijeniti pravu implementaciju bas zato sto servis ovisi o IObavijestOOdgovoru (DIP),
/// i postuje isti ugovor - nikad ne baca iznimku (LSP).
/// </summary>
internal sealed class ZabiljezenaObavijest : IObavijestOOdgovoru
{
    public List<ObavijestOOdgovoru> Poslano { get; } = new();

    public Task ObavijestiAsync(ObavijestOOdgovoru obavijest)
    {
        Poslano.Add(obavijest);
        return Task.CompletedTask;
    }
}

/// <summary>Obavijest koja uvijek pukne, za provjeru da neuspjeh ne rusi objavu odgovora.</summary>
internal sealed class ObavijestKojaPuca : IObavijestOOdgovoru
{
    public Task ObavijestiAsync(ObavijestOOdgovoru obavijest) =>
        throw new InvalidOperationException("mail server nedostupan");
}

/// <summary>
/// TIM4-46: odgovor na feedback.
/// Kriteriji: odgovoriti smije svaki prijavljeni korisnik (i vlasnik projekta); odgovori su
/// ravna lista, samo jedna razina; autor feedbacka dobiva obavijest; odgovor se moze obrisati.
/// </summary>
public class OdgovoriTesti
{
    private static (IOdgovoriPisanje Servis, ZabiljezenaObavijest Obavijest) Servis(TestBaza b)
    {
        var obavijest = new ZabiljezenaObavijest();
        return (new OdgovoriPisanjeServis(
            b.Db, obavijest,
            new IPraviloOdgovora[] { new TekstOdgovoraJeObavezan(), new FeedbackMoraPrimatiOdgovore() },
            new IPraviloBrisanjaOdgovora[] { new SamoAutorBriseOdgovor(), new ObrisanOdgovorSeViseNeDira() }),
            obavijest);
    }

    /// <summary>Ivan ostavi komentar na Anin projekt; vraca id tog komentara.</summary>
    private static async Task<int> KomentarIvanaAsync(TestBaza b)
    {
        await b.Pisanje().ObjaviAsync(new NoviFeedback(b.Projekt.Id, "Ivanov komentar", 4), b.Ivan.Id);
        return await b.ZadnjiFeedbackIdAsync();
    }

    // --- objava odgovora ---

    [Fact]
    public async Task Odgovor_BiloKojiPrijavljeniKorisnik_Prolazi()
    {
        using var b = new TestBaza();
        var (servis, _) = Servis(b);
        var feedbackId = await KomentarIvanaAsync(b);

        var rezultat = await servis.ObjaviAsync(new NoviOdgovor(feedbackId, "  Hvala na povratnoj informaciji.  "), b.Admin.Id);

        Assert.True(rezultat.Uspjeh);

        var odgovor = await b.Db.OdgovoriNaFeedback.AsNoTracking().SingleAsync();
        Assert.Equal(feedbackId, odgovor.FeedbackId);
        Assert.Equal(b.Admin.Id, odgovor.AutorId);
        Assert.Equal("Hvala na povratnoj informaciji.", odgovor.Tekst);
        Assert.False(odgovor.JeObrisan);
    }

    [Fact]
    public async Task Odgovor_VlasnikProjekta_SmijeOdgovoriti()
    {
        using var b = new TestBaza();
        var (servis, _) = Servis(b);
        var feedbackId = await KomentarIvanaAsync(b);

        // Ana je vlasnica projekta; kriterij izricito kaze da i ona smije odgovoriti.
        var rezultat = await servis.ObjaviAsync(new NoviOdgovor(feedbackId, "Hvala, ispravit cemo."), b.Ana.Id);

        Assert.True(rezultat.Uspjeh);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Odgovor_PrazanTekst_Odbijen(string tekst)
    {
        using var b = new TestBaza();
        var (servis, _) = Servis(b);
        var feedbackId = await KomentarIvanaAsync(b);

        Assert.False((await servis.ObjaviAsync(new NoviOdgovor(feedbackId, tekst), b.Ana.Id)).Uspjeh);
        Assert.Empty(b.Db.OdgovoriNaFeedback);
    }

    [Fact]
    public async Task Odgovor_NaNepostojeciKomentar_Odbijen()
    {
        using var b = new TestBaza();
        var (servis, _) = Servis(b);

        Assert.False((await servis.ObjaviAsync(new NoviOdgovor(9999, "Tekst"), b.Ana.Id)).Uspjeh);
    }

    [Fact]
    public async Task Odgovor_NaObrisanKomentar_Odbijen()
    {
        using var b = new TestBaza();
        var (servis, _) = Servis(b);
        var feedbackId = await KomentarIvanaAsync(b);
        await b.Pisanje().ObrisiAsync(feedbackId, b.Ivan.Id);

        Assert.False((await servis.ObjaviAsync(new NoviOdgovor(feedbackId, "Tekst"), b.Ana.Id)).Uspjeh);
        Assert.Empty(b.Db.OdgovoriNaFeedback);
    }

    // --- obavijest autoru (kriterij prihvacanja) ---

    [Fact]
    public async Task Odgovor_SaljeObavijestAutoruKomentara()
    {
        using var b = new TestBaza();
        var (servis, obavijest) = Servis(b);
        var feedbackId = await KomentarIvanaAsync(b);

        await servis.ObjaviAsync(new NoviOdgovor(feedbackId, "Moj odgovor"), b.Admin.Id);

        var poslana = Assert.Single(obavijest.Poslano);
        Assert.Equal(b.Ivan.Email, poslana.PrimateljEmail);     // ide autoru komentara
        Assert.Equal("Ivan", poslana.PrimateljIme);
        Assert.Contains("Admin", poslana.AutorOdgovoraIme);
        Assert.Equal("Moj odgovor", poslana.TekstOdgovora);
        Assert.Equal(b.Projekt.Id, poslana.ProjektId);
    }

    [Fact]
    public async Task Odgovor_NaVlastitiKomentar_NeSaljeObavijestSamomeSebi()
    {
        using var b = new TestBaza();
        var (servis, obavijest) = Servis(b);
        var feedbackId = await KomentarIvanaAsync(b);

        await servis.ObjaviAsync(new NoviOdgovor(feedbackId, "Dopuna vlastitog komentara"), b.Ivan.Id);

        Assert.Empty(obavijest.Poslano);
    }

    [Fact]
    public async Task Odgovor_KadObavijestPukne_OdgovorOstajeSpremljen()
    {
        using var b = new TestBaza();
        var feedbackId = await KomentarIvanaAsync(b);

        var servis = new OdgovoriPisanjeServis(
            b.Db, new ObavijestKojaPuca(),
            new IPraviloOdgovora[] { new TekstOdgovoraJeObavezan(), new FeedbackMoraPrimatiOdgovore() },
            new IPraviloBrisanjaOdgovora[] { new SamoAutorBriseOdgovor() });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => servis.ObjaviAsync(new NoviOdgovor(feedbackId, "Odgovor"), b.Admin.Id));

        // Odgovor je spremljen prije slanja obavijesti, pa iznimka ne smije ponistiti upis.
        Assert.Equal(1, await b.Db.OdgovoriNaFeedback.CountAsync());
    }

    // --- brisanje odgovora ---

    [Fact]
    public async Task Brisanje_VlastitogOdgovora_JeSoftDelete()
    {
        using var b = new TestBaza();
        var (servis, _) = Servis(b);
        var feedbackId = await KomentarIvanaAsync(b);
        await servis.ObjaviAsync(new NoviOdgovor(feedbackId, "Odgovor"), b.Admin.Id);
        var id = await b.Db.OdgovoriNaFeedback.Select(o => o.Id).SingleAsync();

        Assert.True((await servis.ObrisiAsync(id, b.Admin.Id)).Uspjeh);

        var odgovor = await b.Db.OdgovoriNaFeedback.AsNoTracking().SingleAsync();
        Assert.True(odgovor.JeObrisan);
        Assert.NotNull(odgovor.DatumBrisanja);
        Assert.Equal("Odgovor", odgovor.Tekst);   // tekst ostaje u bazi
    }

    [Fact]
    public async Task Brisanje_TudegOdgovora_Odbijeno()
    {
        using var b = new TestBaza();
        var (servis, _) = Servis(b);
        var feedbackId = await KomentarIvanaAsync(b);
        await servis.ObjaviAsync(new NoviOdgovor(feedbackId, "Odgovor"), b.Admin.Id);
        var id = await b.Db.OdgovoriNaFeedback.Select(o => o.Id).SingleAsync();

        Assert.False((await servis.ObrisiAsync(id, b.Ana.Id)).Uspjeh);
        Assert.False((await b.Db.OdgovoriNaFeedback.AsNoTracking().SingleAsync()).JeObrisan);
    }

    [Fact]
    public async Task Brisanje_DvaPuta_DrugiPutOdbijeno()
    {
        using var b = new TestBaza();
        var (servis, _) = Servis(b);
        var feedbackId = await KomentarIvanaAsync(b);
        await servis.ObjaviAsync(new NoviOdgovor(feedbackId, "Odgovor"), b.Admin.Id);
        var id = await b.Db.OdgovoriNaFeedback.Select(o => o.Id).SingleAsync();

        Assert.True((await servis.ObrisiAsync(id, b.Admin.Id)).Uspjeh);
        Assert.False((await servis.ObrisiAsync(id, b.Admin.Id)).Uspjeh);
    }

    [Fact]
    public async Task Brisanje_IzbacujeOdgovorIzPrikaza()
    {
        using var b = new TestBaza();
        var (servis, _) = Servis(b);
        var feedbackId = await KomentarIvanaAsync(b);

        await servis.ObjaviAsync(new NoviOdgovor(feedbackId, "Ostaje"), b.Ana.Id);
        await servis.ObjaviAsync(new NoviOdgovor(feedbackId, "Nestaje"), b.Admin.Id);

        var id = await b.Db.OdgovoriNaFeedback.Where(o => o.AutorId == b.Admin.Id).Select(o => o.Id).SingleAsync();
        await servis.ObrisiAsync(id, b.Admin.Id);

        var vm = await b.Citanje().DohvatiZaProjektAsync(b.Projekt.Id, null, null);

        var komentar = Assert.Single(vm!.Komentari);
        var odgovor = Assert.Single(komentar.Odgovori);
        Assert.Equal("Ostaje", odgovor.Tekst);
    }
}
