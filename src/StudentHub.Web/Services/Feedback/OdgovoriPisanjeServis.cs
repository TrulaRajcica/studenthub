using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Feedback.Obavijesti;
using StudentHub.Web.Services.Feedback.Pravila;

namespace StudentHub.Web.Services.Feedback;

/// <summary>
/// Jedina odgovornost: promjene nad odgovorima na feedback (TIM4-46).
///
/// Servis ne zna koja pravila vrijede ni kako se salje obavijest - oboje dobiva kroz
/// konstruktor, kao apstrakcije (DIP). Dodavanje pravila ili drugog kanala obavijesti
/// ne mijenja nijedan redak ove klase (OCP).
/// </summary>
public class OdgovoriPisanjeServis : IOdgovoriPisanje
{
    private readonly StudentHubDbContext _db;
    private readonly IObavijestOOdgovoru _obavijest;
    private readonly IEnumerable<IPraviloOdgovora> _pravilaObjave;
    private readonly IEnumerable<IPraviloBrisanjaOdgovora> _pravilaBrisanja;

    public OdgovoriPisanjeServis(
        StudentHubDbContext db,
        IObavijestOOdgovoru obavijest,
        IEnumerable<IPraviloOdgovora> pravilaObjave,
        IEnumerable<IPraviloBrisanjaOdgovora> pravilaBrisanja)
    {
        _db = db;
        _obavijest = obavijest;
        _pravilaObjave = pravilaObjave;
        _pravilaBrisanja = pravilaBrisanja;
    }

    public async Task<RezultatFeedbacka> ObjaviAsync(NoviOdgovor podaci, int autorId)
    {
        foreach (var pravilo in _pravilaObjave)
        {
            var greska = await pravilo.ProvjeriAsync(podaci, autorId, _db);
            if (greska is not null) return RezultatFeedbacka.Problem(greska);
        }

        var odgovor = new OdgovorNaFeedback
        {
            FeedbackId = podaci.FeedbackId,
            AutorId = autorId,
            Tekst = podaci.Tekst.Trim(),
            DatumKreiranja = DateTime.UtcNow
        };

        _db.OdgovoriNaFeedback.Add(odgovor);
        await _db.SaveChangesAsync();

        await ObavijestiAutoraAsync(podaci.FeedbackId, autorId, odgovor.Tekst);

        return RezultatFeedbacka.Ok;
    }

    public async Task<RezultatFeedbacka> ObrisiAsync(int odgovorId, int autorId)
    {
        var odgovor = await _db.OdgovoriNaFeedback.FirstOrDefaultAsync(o => o.Id == odgovorId);
        if (odgovor is null) return RezultatFeedbacka.Problem("Odgovor ne postoji.");

        foreach (var pravilo in _pravilaBrisanja)
        {
            var greska = await pravilo.ProvjeriAsync(odgovor, autorId, _db);
            if (greska is not null) return RezultatFeedbacka.Problem(greska);
        }

        odgovor.JeObrisan = true;
        odgovor.DatumBrisanja = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return RezultatFeedbacka.Ok;
    }

    /// <summary>
    /// Kriterij prihvacanja: autor feedbacka dobiva obavijest o odgovoru.
    /// Salje se tek nakon uspjesnog spremanja i ne salje se samome sebi.
    /// </summary>
    private async Task ObavijestiAutoraAsync(int feedbackId, int autorOdgovoraId, string tekst)
    {
        var podaci = await _db.Feedbackovi
            .AsNoTracking()
            .Where(f => f.Id == feedbackId)
            .Select(f => new
            {
                AutorFeedbackaId = f.AutorId,
                Email = f.Autor!.Email,
                Ime = f.Autor!.Ime,
                ProjektId = f.ProjektId,
                NazivProjekta = f.Projekt!.Naziv
            })
            .FirstOrDefaultAsync();

        if (podaci is null) return;

        // Odgovor na vlastiti komentar ne salje obavijest samome sebi.
        if (podaci.AutorFeedbackaId == autorOdgovoraId) return;

        var autorOdgovora = await _db.Korisnici
            .AsNoTracking()
            .Where(k => k.Id == autorOdgovoraId)
            .Select(k => k.Ime + " " + k.Prezime)
            .FirstOrDefaultAsync() ?? "Korisnik";

        await _obavijest.ObavijestiAsync(new ObavijestOOdgovoru(
            podaci.Email, podaci.Ime, autorOdgovora, podaci.NazivProjekta, podaci.ProjektId, tekst));
    }
}
