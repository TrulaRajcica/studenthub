using Moq;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Feedback;
using StudentHub.Web.Services.Feedback.Pravila;
using StudentHub.Web.Services.Oglasi;
using StudentHub.Web.Services.Oglasi.Pravila;
using StudentHub.Web.Services.Suradnja.Ponude.Pravila;
using StudentHub.Web.Services.Vjestine;

namespace StudentHub.Tests;

/// <summary>
/// Jedinicni testovi pojedinacnih pravila modula 3 (TIM4-206).
///
/// Pravila su najmanje jedinice u ovom dizajnu i zato se testiraju izravno. Testovi kroz
/// servis ili kroz HTTP ne stignu do svake grane: cim ranije pravilo odbije zahtjev,
/// kasnija se ne izvrse, pa im granice ostanu nepokrivene. Ovdje se svako pravilo pita
/// samo za sebe, bez servisa, bez kontrolera i bez HTTP-a.
/// </summary>
public class PravilaModula3Testi
{
    // ---------- obavezni tekstovi ----------

    [Theory]
    [InlineData("", "Komentar ne smije biti prazan.")]
    [InlineData("   ", "Komentar ne smije biti prazan.")]
    [InlineData(null, "Komentar ne smije biti prazan.")]
    public void KomentarJeObavezan_prazan_tekst_odbija(string? komentar, string ocekivano) =>
        Assert.Equal(ocekivano, KomentarJeObavezan.Provjeri(komentar));

    [Fact]
    public void KomentarJeObavezan_predug_tekst_odbija() =>
        Assert.Equal($"Komentar smije imati najviše {KomentarJeObavezan.NajviseZnakova} znakova.",
            KomentarJeObavezan.Provjeri(new string('a', KomentarJeObavezan.NajviseZnakova + 1)));

    [Fact]
    public void KomentarJeObavezan_na_granici_duljine_prolazi() =>
        Assert.Null(KomentarJeObavezan.Provjeri(new string('a', KomentarJeObavezan.NajviseZnakova)));

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public void TekstOdgovoraJeObavezan_prazan_tekst_odbija(string? tekst) =>
        Assert.Equal("Odgovor ne smije biti prazan.", TekstOdgovoraJeObavezan.Provjeri(tekst));

    [Fact]
    public void TekstOdgovoraJeObavezan_predug_tekst_odbija() =>
        Assert.Equal($"Odgovor smije imati najviše {TekstOdgovoraJeObavezan.NajviseZnakova} znakova.",
            TekstOdgovoraJeObavezan.Provjeri(new string('a', TekstOdgovoraJeObavezan.NajviseZnakova + 1)));

    [Fact]
    public void TekstOdgovoraJeObavezan_uobicajen_tekst_prolazi() =>
        Assert.Null(TekstOdgovoraJeObavezan.Provjeri("Hvala na komentaru."));

    // ---------- naziv i opis uloge ----------

    private static NoviOglas Oglas(string nazivUloge = "Tester", string opis = "Pise testove.") =>
        new(1, nazivUloge, opis, 1, []);

    [Fact]
    public async Task NazivUlogeJeObavezan_prazan_naziv_odbija() =>
        Assert.Equal("Naziv uloge ne smije biti prazan.",
            await new NazivUlogeJeObavezan().ProvjeriAsync(Oglas(nazivUloge: "   "), 1, null!));

    [Fact]
    public async Task NazivUlogeJeObavezan_predug_naziv_odbija() =>
        Assert.Equal("Naziv uloge smije imati najviše 100 znakova.",
            await new NazivUlogeJeObavezan().ProvjeriAsync(Oglas(nazivUloge: new string('a', 101)), 1, null!));

    [Fact]
    public async Task NazivUlogeJeObavezan_uobicajen_naziv_prolazi() =>
        Assert.Null(await new NazivUlogeJeObavezan().ProvjeriAsync(Oglas(), 1, null!));

    [Fact]
    public async Task OpisUlogeJeObavezan_prazan_opis_odbija() =>
        Assert.Equal("Opis uloge ne smije biti prazan.",
            await new OpisUlogeJeObavezan().ProvjeriAsync(Oglas(opis: ""), 1, null!));

    [Fact]
    public async Task OpisUlogeJeObavezan_predug_opis_odbija() =>
        Assert.Equal($"Opis smije imati najviše {OpisUlogeJeObavezan.NajviseZnakova} znakova.",
            await new OpisUlogeJeObavezan().ProvjeriAsync(
                Oglas(opis: new string('a', OpisUlogeJeObavezan.NajviseZnakova + 1)), 1, null!));

    [Fact]
    public async Task OpisUlogeJeObavezan_uobicajen_opis_prolazi() =>
        Assert.Null(await new OpisUlogeJeObavezan().ProvjeriAsync(Oglas(), 1, null!));

    // ---------- tražene vještine ----------

    /// <summary>Katalog vjestina je dubler: pravilo ne smije ovisiti o tome odakle popis dolazi.</summary>
    private static TrazeneVjestineMorajuPostojati PraviloVjestina(params int[] poznati)
    {
        var katalog = new Mock<IKatalogVjestina>();
        katalog.Setup(k => k.SveAsync())
               .ReturnsAsync(poznati.Select(id => new VjestinaStavka(id, $"Vjestina {id}")).ToArray());

        return new TrazeneVjestineMorajuPostojati(katalog.Object);
    }

    [Fact]
    public async Task TrazeneVjestineMorajuPostojati_prazan_odabir_prepusta_drugom_pravilu() =>
        Assert.Null(await PraviloVjestina(1, 2).ProvjeriAsync(Oglas(), vlasnikId: 1, null!));

    [Fact]
    public async Task TrazeneVjestineMorajuPostojati_poznata_vjestina_prolazi()
    {
        var podaci = new NoviOglas(1, "Tester", "Pise testove.", 1, [2]);

        Assert.Null(await PraviloVjestina(1, 2).ProvjeriAsync(podaci, vlasnikId: 1, null!));
    }

    [Fact]
    public async Task TrazeneVjestineMorajuPostojati_izmisljena_vjestina_odbija()
    {
        var podaci = new NoviOglas(1, "Tester", "Pise testove.", 1, [999999]);

        Assert.Contains("nema na popisu",
            await PraviloVjestina(1, 2).ProvjeriAsync(podaci, vlasnikId: 1, null!));
    }

    // ---------- odgovori na komentar ----------

    [Fact]
    public async Task FeedbackMoraPrimatiOdgovore_nepostojeci_komentar_odbija()
    {
        using var baza = new TestBaza();

        Assert.Equal("Komentar ne postoji.", await new FeedbackMoraPrimatiOdgovore()
            .ProvjeriAsync(new NoviOdgovor(999999, "Odgovor."), baza.Ana.Id, baza.Db));
    }

    [Fact]
    public async Task FeedbackMoraPrimatiOdgovore_obrisan_komentar_odbija()
    {
        using var baza = new TestBaza();
        baza.DodajFeedback(baza.Ivan, ocjena: 4);
        var feedback = baza.Db.Feedbackovi.Single();
        feedback.JeObrisan = true;
        baza.Db.SaveChanges();

        Assert.Equal("Na obrisan komentar se ne može odgovoriti.", await new FeedbackMoraPrimatiOdgovore()
            .ProvjeriAsync(new NoviOdgovor(feedback.Id, "Odgovor."), baza.Ana.Id, baza.Db));
    }

    [Fact]
    public async Task FeedbackMoraPrimatiOdgovore_neobjavljen_projekt_odbija()
    {
        using var baza = new TestBaza();
        baza.DodajFeedback(baza.Ivan, ocjena: 4);
        var feedback = baza.Db.Feedbackovi.Single();
        baza.Projekt.JeObjavljen = false;
        baza.Db.SaveChanges();

        Assert.Equal("Projekt nije objavljen pa rasprava nije dostupna.", await new FeedbackMoraPrimatiOdgovore()
            .ProvjeriAsync(new NoviOdgovor(feedback.Id, "Odgovor."), baza.Ana.Id, baza.Db));
    }

    [Fact]
    public async Task FeedbackMoraPrimatiOdgovore_na_javnom_projektu_prolazi()
    {
        using var baza = new TestBaza();
        baza.DodajFeedback(baza.Ivan, ocjena: 4);
        var feedback = baza.Db.Feedbackovi.Single();

        Assert.Null(await new FeedbackMoraPrimatiOdgovore()
            .ProvjeriAsync(new NoviOdgovor(feedback.Id, "Odgovor."), baza.Ana.Id, baza.Db));
    }

    // ---------- povlačenje ponude ----------

    [Fact]
    public async Task SamoKandidatPovlaciSvoju_tudja_ponuda_odbija()
    {
        var ponuda = new Ponuda { Id = 1, KandidatId = 7 };

        Assert.Equal("Možeš povući samo vlastitu ponudu.",
            await new SamoKandidatPovlaciSvoju().ProvjeriAsync(ponuda, kandidatId: 8));
    }

    [Fact]
    public async Task SamoKandidatPovlaciSvoju_vlastita_ponuda_prolazi()
    {
        var ponuda = new Ponuda { Id = 1, KandidatId = 7 };

        Assert.Null(await new SamoKandidatPovlaciSvoju().ProvjeriAsync(ponuda, kandidatId: 7));
    }
}
