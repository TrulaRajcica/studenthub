using System.Net;
using Microsoft.EntityFrameworkCore;

namespace StudentHub.Tests.Integracija;

/// <summary>
/// Integracijski testovi FeedbackControllera (TIM4-206, modul 3).
///
/// Bez dublera: objava, uredivanje i brisanje komentara te odgovori na komentar idu kroz
/// pravi HTTP zahtjev, pravila feedbacka, racunanje prosjecne ocjene i pravu bazu.
/// Posebno se pazi na soft delete: obrisan komentar ostaje u bazi, ali se ne prikazuje.
/// </summary>
public class FeedbackControllerIntegracijskiTesti : IClassFixture<StudentHubAplikacija>
{
    private readonly StudentHubAplikacija _aplikacija;

    public FeedbackControllerIntegracijskiTesti(StudentHubAplikacija aplikacija) => _aplikacija = aplikacija;

    // ---------- pomocnici ----------

    /// <summary>Objavljen projekt Ane, na koji Ivan smije ostaviti feedback.</summary>
    private async Task<int> StvoriProjektAsync(HttpClient vlasnik, string naziv)
    {
        var token = await StudentHubAplikacija.TokenAsync(vlasnik, "/Projekti/Novi");
        var kategorijaId = await _aplikacija.UBaziAsync(db => db.Kategorije.Select(k => k.Id).FirstAsync());

        var odgovor = await vlasnik.PostAsync("/Projekti/Novi", StudentHubAplikacija.Obrazac(new()
        {
            ["Naziv"] = naziv,
            ["Opis"] = "Projekt nastao kroz integracijski test feedbacka.",
            ["KategorijaId"] = kategorijaId.ToString(),
            ["Objavi"] = "true",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);

        return await _aplikacija.UBaziAsync(db =>
            db.Projekti.Where(p => p.Naziv == naziv).Select(p => p.Id).FirstAsync());
    }

    private static async Task<HttpResponseMessage> ObjaviAsync(
        HttpClient klijent, int projektId, string komentar, int ocjena = 4)
    {
        var token = await StudentHubAplikacija.TokenAsync(klijent, "/Projekti/Novi");

        return await klijent.PostAsync("/Feedback/Objavi", StudentHubAplikacija.Obrazac(new()
        {
            ["ProjektId"] = projektId.ToString(),
            ["Komentar"] = komentar,
            ["Ocjena"] = ocjena.ToString(),
            ["__RequestVerificationToken"] = token
        }));
    }

    /// <summary>Projekt Ane s jednim Ivanovim komentarom; vraca projekt, komentar i Ivanov klijent.</summary>
    private async Task<(int ProjektId, int FeedbackId, HttpClient Autor)> ProjektSKomentaromAsync(string biljeg)
    {
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Projekt {biljeg}");

        var autor = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);
        await ObjaviAsync(autor, projektId, $"Komentar {biljeg}");

        var feedbackId = await _aplikacija.UBaziAsync(db =>
            db.Feedbackovi.Where(f => f.Komentar == $"Komentar {biljeg}").Select(f => f.Id).SingleAsync());

        return (projektId, feedbackId, autor);
    }

    private static async Task OdgovoriAsync(
        HttpClient klijent, int feedbackId, int projektId, string tekst)
    {
        var token = await StudentHubAplikacija.TokenAsync(klijent, "/Projekti/Novi");

        var odgovor = await klijent.PostAsync("/Feedback/Odgovori", StudentHubAplikacija.Obrazac(new()
        {
            ["FeedbackId"] = feedbackId.ToString(),
            ["ProjektId"] = projektId.ToString(),
            ["Tekst"] = tekst,
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
    }

    /// <summary>Slijedi preusmjeravanje i vraca dekodiran HTML odredisne stranice.</summary>
    private static async Task<string> SlijediAsync(HttpClient klijent, HttpResponseMessage odgovor)
    {
        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
        return WebUtility.HtmlDecode(await klijent.GetStringAsync(odgovor.Headers.Location!.ToString()));
    }

    private static async Task<string> TekstAsync(HttpResponseMessage odgovor) =>
        WebUtility.HtmlDecode(await odgovor.Content.ReadAsStringAsync());

    private static string Biljeg() => Guid.NewGuid().ToString("N")[..8];

    // ---------- stara ruta ----------

    [Fact]
    public async Task Projekt_preusmjerava_na_detalje_projekta()
    {
        var gost = _aplikacija.StvoriKlijenta();

        var odgovor = await gost.GetAsync("/Feedback/Projekt/7");

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
        Assert.Contains("/Projekti/Detalji/7", odgovor.Headers.Location!.ToString());
    }

    // ---------- objava ----------

    [Fact]
    public async Task Objavi_bez_prijave_vodi_na_prijavu()
    {
        var gost = _aplikacija.StvoriKlijenta();
        var token = await StudentHubAplikacija.TokenAsync(gost, "/Racun/Prijava");

        var odgovor = await gost.PostAsync("/Feedback/Objavi", StudentHubAplikacija.Obrazac(new()
        {
            ["ProjektId"] = "1",
            ["Komentar"] = "Komentar neprijavljenog korisnika.",
            ["Ocjena"] = "5",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
        Assert.Contains("/Racun/Prijava", odgovor.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Objavi_bez_tokena_vraca_400()
    {
        var autor = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);

        var odgovor = await autor.PostAsync("/Feedback/Objavi", StudentHubAplikacija.Obrazac(new()
        {
            ["ProjektId"] = "1",
            ["Komentar"] = "Komentar bez antiforgery tokena.",
            ["Ocjena"] = "5"
        }));

        Assert.Equal(HttpStatusCode.BadRequest, odgovor.StatusCode);
    }

    [Fact]
    public async Task Objavi_prazan_komentar_vraca_gresku_i_ne_sprema_nista()
    {
        var biljeg = Biljeg();
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Projekt {biljeg}");
        var autor = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);

        var odgovor = await ObjaviAsync(autor, projektId, komentar: "");

        var html = await SlijediAsync(autor, odgovor);
        Assert.Contains("Komentar ne smije biti prazan.", html);
        Assert.False(await _aplikacija.UBaziAsync(db => db.Feedbackovi.AnyAsync(f => f.ProjektId == projektId)));
    }

    [Fact]
    public async Task Objavi_s_ocjenom_izvan_raspona_vraca_gresku()
    {
        var biljeg = Biljeg();
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Projekt {biljeg}");
        var autor = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);

        var odgovor = await ObjaviAsync(autor, projektId, $"Komentar {biljeg}", ocjena: 9);

        var html = await SlijediAsync(autor, odgovor);
        Assert.Contains("Ocjena mora biti cijeli broj od 1 do 5.", html);
        Assert.False(await _aplikacija.UBaziAsync(db => db.Feedbackovi.AnyAsync(f => f.ProjektId == projektId)));
    }

    [Fact]
    public async Task Objavi_ispravan_feedback_sprema_ga_i_prikazuje_na_projektu()
    {
        var biljeg = Biljeg();
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Projekt {biljeg}");
        var autor = await _aplikacija.PrijavljenKlijentAsync(StudentHubAplikacija.IvanovEmail);

        var odgovor = await ObjaviAsync(autor, projektId, $"Komentar {biljeg}", ocjena: 5);

        var html = await SlijediAsync(autor, odgovor);
        Assert.Contains("Komentar je objavljen.", html);
        Assert.Contains($"Komentar {biljeg}", html);

        var feedback = await _aplikacija.UBaziAsync(db =>
            db.Feedbackovi.SingleAsync(f => f.ProjektId == projektId));

        Assert.Equal(5, feedback.Ocjena);
        Assert.False(feedback.JeObrisan);
    }

    [Fact]
    public async Task Objavi_na_vlastiti_projekt_vraca_gresku()
    {
        var biljeg = Biljeg();
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var projektId = await StvoriProjektAsync(vlasnica, $"Projekt {biljeg}");

        var odgovor = await ObjaviAsync(vlasnica, projektId, $"Sam sebe hvalim {biljeg}");

        var html = await SlijediAsync(vlasnica, odgovor);
        Assert.Contains("Na vlastiti projekt ne možeš ostaviti ocjenu.", html);
        Assert.False(await _aplikacija.UBaziAsync(db => db.Feedbackovi.AnyAsync(f => f.ProjektId == projektId)));
    }

    [Fact]
    public async Task Objavi_drugi_put_na_isti_projekt_vraca_gresku()
    {
        var biljeg = Biljeg();
        var (projektId, _, autor) = await ProjektSKomentaromAsync(biljeg);

        var odgovor = await ObjaviAsync(autor, projektId, $"Jos jedan komentar {biljeg}");

        var html = await SlijediAsync(autor, odgovor);
        Assert.Contains("jedan feedback po korisniku", html);
        Assert.Equal(1, await _aplikacija.UBaziAsync(db => db.Feedbackovi.CountAsync(f => f.ProjektId == projektId)));
    }

    // ---------- uredivanje ----------

    [Fact]
    public async Task Uredi_bez_prijave_vodi_na_prijavu()
    {
        var gost = _aplikacija.StvoriKlijenta();

        var odgovor = await gost.GetAsync("/Feedback/Uredi/1");

        Assert.Equal(HttpStatusCode.Found, odgovor.StatusCode);
        Assert.Contains("/Racun/Prijava", odgovor.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Uredi_tudji_komentar_vraca_404()
    {
        var biljeg = Biljeg();
        var (_, feedbackId, _) = await ProjektSKomentaromAsync(biljeg);

        var netkoDrugi = await _aplikacija.PrijavljenKlijentAsync();
        var odgovor = await netkoDrugi.GetAsync($"/Feedback/Uredi/{feedbackId}");

        Assert.Equal(HttpStatusCode.NotFound, odgovor.StatusCode);
    }

    [Fact]
    public async Task Uredi_vlastiti_komentar_vraca_popunjen_obrazac()
    {
        var biljeg = Biljeg();
        var (_, feedbackId, autor) = await ProjektSKomentaromAsync(biljeg);

        var odgovor = await autor.GetAsync($"/Feedback/Uredi/{feedbackId}");

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
        Assert.Contains($"Komentar {biljeg}", await TekstAsync(odgovor));
    }

    [Fact]
    public async Task Uredi_mijenja_komentar_i_ocjenu()
    {
        var biljeg = Biljeg();
        var (projektId, feedbackId, autor) = await ProjektSKomentaromAsync(biljeg);
        var token = await StudentHubAplikacija.TokenAsync(autor, $"/Feedback/Uredi/{feedbackId}");

        var odgovor = await autor.PostAsync("/Feedback/Uredi", StudentHubAplikacija.Obrazac(new()
        {
            ["FeedbackId"] = feedbackId.ToString(),
            ["ProjektId"] = projektId.ToString(),
            ["Komentar"] = $"Izmijenjeni komentar {biljeg}",
            ["Ocjena"] = "2",
            ["__RequestVerificationToken"] = token
        }));

        var html = await SlijediAsync(autor, odgovor);
        Assert.Contains("Komentar je izmijenjen.", html);

        var feedback = await _aplikacija.UBaziAsync(db => db.Feedbackovi.SingleAsync(f => f.Id == feedbackId));
        Assert.Equal($"Izmijenjeni komentar {biljeg}", feedback.Komentar);
        Assert.Equal(2, feedback.Ocjena);
        Assert.NotNull(feedback.DatumAzuriranja);
    }

    [Fact]
    public async Task Uredi_s_praznim_komentarom_vraca_obrazac_s_greskom()
    {
        var biljeg = Biljeg();
        var (projektId, feedbackId, autor) = await ProjektSKomentaromAsync(biljeg);
        var token = await StudentHubAplikacija.TokenAsync(autor, $"/Feedback/Uredi/{feedbackId}");

        var odgovor = await autor.PostAsync("/Feedback/Uredi", StudentHubAplikacija.Obrazac(new()
        {
            ["FeedbackId"] = feedbackId.ToString(),
            ["ProjektId"] = projektId.ToString(),
            ["Komentar"] = "",
            ["Ocjena"] = "3",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
        Assert.Contains("Komentar ne smije biti prazan.", await TekstAsync(odgovor));

        var komentar = await _aplikacija.UBaziAsync(db =>
            db.Feedbackovi.Where(f => f.Id == feedbackId).Select(f => f.Komentar).SingleAsync());

        Assert.Equal($"Komentar {biljeg}", komentar);
    }

    [Fact]
    public async Task Uredi_tudji_komentar_vraca_obrazac_s_greskom_pravila()
    {
        var biljeg = Biljeg();
        var (projektId, feedbackId, _) = await ProjektSKomentaromAsync(biljeg);

        var netkoDrugi = await _aplikacija.PrijavljenKlijentAsync();
        var token = await StudentHubAplikacija.TokenAsync(netkoDrugi, "/Projekti/Novi");

        var odgovor = await netkoDrugi.PostAsync("/Feedback/Uredi", StudentHubAplikacija.Obrazac(new()
        {
            ["FeedbackId"] = feedbackId.ToString(),
            ["ProjektId"] = projektId.ToString(),
            ["Komentar"] = "Mijenjam tudji komentar.",
            ["Ocjena"] = "1",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.OK, odgovor.StatusCode);
        Assert.Contains("samo vlastiti komentar", await TekstAsync(odgovor));

        var komentar = await _aplikacija.UBaziAsync(db =>
            db.Feedbackovi.Where(f => f.Id == feedbackId).Select(f => f.Komentar).SingleAsync());

        Assert.Equal($"Komentar {biljeg}", komentar);
    }

    // ---------- brisanje ----------

    [Fact]
    public async Task Obrisi_vlastiti_komentar_ga_oznacava_obrisanim()
    {
        var biljeg = Biljeg();
        var (projektId, feedbackId, autor) = await ProjektSKomentaromAsync(biljeg);
        var token = await StudentHubAplikacija.TokenAsync(autor, "/Projekti/Novi");

        var odgovor = await autor.PostAsync($"/Feedback/Obrisi/{feedbackId}", StudentHubAplikacija.Obrazac(new()
        {
            ["projektId"] = projektId.ToString(),
            ["__RequestVerificationToken"] = token
        }));

        var html = await SlijediAsync(autor, odgovor);
        Assert.Contains("Komentar je obrisan.", html);
        Assert.DoesNotContain($"Komentar {biljeg}", html);

        // soft delete: zapis ostaje u bazi zbog povijesti
        var feedback = await _aplikacija.UBaziAsync(db => db.Feedbackovi.SingleAsync(f => f.Id == feedbackId));
        Assert.True(feedback.JeObrisan);
        Assert.NotNull(feedback.DatumBrisanja);
    }

    [Fact]
    public async Task Obrisi_tudji_komentar_vraca_gresku()
    {
        var biljeg = Biljeg();
        var (projektId, feedbackId, _) = await ProjektSKomentaromAsync(biljeg);

        var netkoDrugi = await _aplikacija.PrijavljenKlijentAsync();
        var token = await StudentHubAplikacija.TokenAsync(netkoDrugi, "/Projekti/Novi");

        var odgovor = await netkoDrugi.PostAsync($"/Feedback/Obrisi/{feedbackId}", StudentHubAplikacija.Obrazac(new()
        {
            ["projektId"] = projektId.ToString(),
            ["__RequestVerificationToken"] = token
        }));

        var html = await SlijediAsync(netkoDrugi, odgovor);
        Assert.Contains("samo vlastiti komentar", html);
        Assert.False(await _aplikacija.UBaziAsync(db =>
            db.Feedbackovi.Where(f => f.Id == feedbackId).Select(f => f.JeObrisan).SingleAsync()));
    }

    // ---------- odgovori ----------

    [Fact]
    public async Task Odgovori_objavljuje_odgovor_na_komentar()
    {
        var biljeg = Biljeg();
        var (projektId, feedbackId, _) = await ProjektSKomentaromAsync(biljeg);

        // kriterij TIM4-46: odgovoriti smije svaki prijavljeni korisnik, pa i vlasnik projekta
        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        await OdgovoriAsync(vlasnica, feedbackId, projektId, $"Hvala na povratnoj informaciji {biljeg}");

        var html = WebUtility.HtmlDecode(await vlasnica.GetStringAsync($"/Projekti/Detalji/{projektId}"));

        Assert.Contains($"Hvala na povratnoj informaciji {biljeg}", html);
        Assert.Equal(1, await _aplikacija.UBaziAsync(db =>
            db.OdgovoriNaFeedback.CountAsync(o => o.FeedbackId == feedbackId)));
    }

    [Fact]
    public async Task Odgovori_s_praznim_tekstom_vraca_gresku()
    {
        var biljeg = Biljeg();
        var (projektId, feedbackId, _) = await ProjektSKomentaromAsync(biljeg);

        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        var token = await StudentHubAplikacija.TokenAsync(vlasnica, "/Projekti/Novi");

        var odgovor = await vlasnica.PostAsync("/Feedback/Odgovori", StudentHubAplikacija.Obrazac(new()
        {
            ["FeedbackId"] = feedbackId.ToString(),
            ["ProjektId"] = projektId.ToString(),
            ["Tekst"] = "",
            ["__RequestVerificationToken"] = token
        }));

        var html = await SlijediAsync(vlasnica, odgovor);
        Assert.Contains("Odgovor ne smije biti prazan.", html);
        Assert.False(await _aplikacija.UBaziAsync(db =>
            db.OdgovoriNaFeedback.AnyAsync(o => o.FeedbackId == feedbackId)));
    }

    [Fact]
    public async Task ObrisiOdgovor_vlastiti_ga_mice_sa_stranice()
    {
        var biljeg = Biljeg();
        var (projektId, feedbackId, _) = await ProjektSKomentaromAsync(biljeg);

        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        await OdgovoriAsync(vlasnica, feedbackId, projektId, $"Odgovor za brisanje {biljeg}");

        var odgovorId = await _aplikacija.UBaziAsync(db =>
            db.OdgovoriNaFeedback.Where(o => o.FeedbackId == feedbackId).Select(o => o.Id).SingleAsync());

        var token = await StudentHubAplikacija.TokenAsync(vlasnica, "/Projekti/Novi");
        var odgovor = await vlasnica.PostAsync($"/Feedback/ObrisiOdgovor/{odgovorId}",
            StudentHubAplikacija.Obrazac(new()
            {
                ["projektId"] = projektId.ToString(),
                ["__RequestVerificationToken"] = token
            }));

        var html = await SlijediAsync(vlasnica, odgovor);
        Assert.Contains("Odgovor je obrisan.", html);
        Assert.DoesNotContain($"Odgovor za brisanje {biljeg}", html);
        Assert.True(await _aplikacija.UBaziAsync(db =>
            db.OdgovoriNaFeedback.Where(o => o.Id == odgovorId).Select(o => o.JeObrisan).SingleAsync()));
    }

    [Fact]
    public async Task ObrisiOdgovor_tudji_vraca_gresku()
    {
        var biljeg = Biljeg();
        var (projektId, feedbackId, autorKomentara) = await ProjektSKomentaromAsync(biljeg);

        var vlasnica = await _aplikacija.PrijavljenKlijentAsync();
        await OdgovoriAsync(vlasnica, feedbackId, projektId, $"Tudji odgovor {biljeg}");

        var odgovorId = await _aplikacija.UBaziAsync(db =>
            db.OdgovoriNaFeedback.Where(o => o.FeedbackId == feedbackId).Select(o => o.Id).SingleAsync());

        var token = await StudentHubAplikacija.TokenAsync(autorKomentara, "/Projekti/Novi");
        var odgovor = await autorKomentara.PostAsync($"/Feedback/ObrisiOdgovor/{odgovorId}",
            StudentHubAplikacija.Obrazac(new()
            {
                ["projektId"] = projektId.ToString(),
                ["__RequestVerificationToken"] = token
            }));

        var html = await SlijediAsync(autorKomentara, odgovor);
        Assert.Contains("samo vlastiti odgovor", html);
        Assert.False(await _aplikacija.UBaziAsync(db =>
            db.OdgovoriNaFeedback.Where(o => o.Id == odgovorId).Select(o => o.JeObrisan).SingleAsync()));
    }
}
