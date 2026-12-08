using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Services.Feedback.Pravila;

namespace StudentHub.Web.Services.Feedback;

/// <summary>
/// Jedina odgovornost: promjene nad feedbackom - objava (TIM4-41), izmjena i brisanje (TIM4-144).
///
/// Servis ne zna koja pravila vrijede ni kako se racuna prosjek. Pravila dobiva kao kolekciju
/// sucelja, a prosjek kroz IProsjekProjekta - oboje izvana, kroz konstruktor (DIP).
/// Zato dodavanje novog pravila ne dira nijedan redak ove klase (OCP).
/// </summary>
public class FeedbackPisanjeServis : IFeedbackPisanje
{
    private readonly StudentHubDbContext _db;
    private readonly IProsjekProjekta _prosjek;
    private readonly IEnumerable<IPraviloFeedbacka> _pravilaObjave;
    private readonly IEnumerable<IPraviloIzmjene> _pravilaIzmjene;

    public FeedbackPisanjeServis(
        StudentHubDbContext db,
        IProsjekProjekta prosjek,
        IEnumerable<IPraviloFeedbacka> pravilaObjave,
        IEnumerable<IPraviloIzmjene> pravilaIzmjene)
    {
        _db = db;
        _prosjek = prosjek;
        _pravilaObjave = pravilaObjave;
        _pravilaIzmjene = pravilaIzmjene;
    }

    public async Task<RezultatFeedbacka> ObjaviAsync(NoviFeedback podaci, int autorId)
    {
        foreach (var pravilo in _pravilaObjave)
        {
            var greska = await pravilo.ProvjeriAsync(podaci, autorId, _db);
            if (greska is not null) return RezultatFeedbacka.Problem(greska);
        }

        _db.Feedbackovi.Add(new Models.Feedback
        {
            ProjektId = podaci.ProjektId,
            AutorId = autorId,
            Komentar = podaci.Komentar.Trim(),
            Ocjena = podaci.Ocjena,
            DatumKreiranja = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        await _prosjek.OsvjeziAsync(podaci.ProjektId);

        return RezultatFeedbacka.Ok;
    }

    public async Task<RezultatFeedbacka> IzmijeniAsync(int feedbackId, int autorId, string komentar, int ocjena)
    {
        var feedback = await _db.Feedbackovi.FirstOrDefaultAsync(f => f.Id == feedbackId);
        if (feedback is null) return RezultatFeedbacka.Problem("Komentar ne postoji.");

        var greskaPrava = await ProvjeriPravaAsync(feedback, autorId);
        if (greskaPrava is not null) return RezultatFeedbacka.Problem(greskaPrava);

        // Sadrzaj se provjerava istim pravilima kao pri objavi, da izmjena ne moze
        // upisati ono sto objava ne bi prihvatila.
        var greskaSadrzaja = KomentarJeObavezan.Provjeri(komentar) ?? OcjenaJeOdJedanDoPet.Provjeri(ocjena);
        if (greskaSadrzaja is not null) return RezultatFeedbacka.Problem(greskaSadrzaja);

        feedback.Komentar = komentar.Trim();
        feedback.Ocjena = ocjena;
        feedback.DatumAzuriranja = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        // Kriterij prihvacanja TIM4-144: nakon izmjene ocjene prosjek se racuna ponovno.
        await _prosjek.OsvjeziAsync(feedback.ProjektId);

        return RezultatFeedbacka.Ok;
    }

    public async Task<RezultatFeedbacka> ObrisiAsync(int feedbackId, int autorId)
    {
        var feedback = await _db.Feedbackovi.FirstOrDefaultAsync(f => f.Id == feedbackId);
        if (feedback is null) return RezultatFeedbacka.Problem("Komentar ne postoji.");

        var greska = await ProvjeriPravaAsync(feedback, autorId);
        if (greska is not null) return RezultatFeedbacka.Problem(greska);

        // Soft delete: zapis ostaje zbog povijesti i odgovora, ali nestaje sa stranice.
        feedback.JeObrisan = true;
        feedback.DatumBrisanja = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        // Kriterij prihvacanja TIM4-144: nakon brisanja prosjek se racuna ponovno.
        await _prosjek.OsvjeziAsync(feedback.ProjektId);

        return RezultatFeedbacka.Ok;
    }

    /// <summary>Prolazi kroz pravila izmjene; servis ne zna koja su ni koliko ih je (LSP).</summary>
    private async Task<string?> ProvjeriPravaAsync(Models.Feedback feedback, int korisnikId)
    {
        foreach (var pravilo in _pravilaIzmjene)
        {
            var greska = await pravilo.ProvjeriAsync(feedback, korisnikId, _db);
            if (greska is not null) return greska;
        }
        return null;
    }
}
