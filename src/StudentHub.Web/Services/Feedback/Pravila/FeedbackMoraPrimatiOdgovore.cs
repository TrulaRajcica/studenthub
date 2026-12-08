using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Feedback.Pravila;

/// <summary>
/// Odgovara se samo na postojeci, neobrisan komentar, i to na projektu koji je jos javan.
///
/// Kriterij TIM4-46 kaze da odgovoriti smije SVAKI prijavljeni korisnik, ukljucujuci vlasnika
/// projekta - zato ovdje nema provjere vlasnistva. Provjerava se samo da rasprava jos postoji.
/// </summary>
public class FeedbackMoraPrimatiOdgovore : IPraviloOdgovora
{
    public async Task<string?> ProvjeriAsync(NoviOdgovor p, int autorId, StudentHubDbContext db)
    {
        var feedback = await db.Feedbackovi
            .AsNoTracking()
            .Include(f => f.Projekt)
            .FirstOrDefaultAsync(f => f.Id == p.FeedbackId);

        if (feedback is null) return "Komentar ne postoji.";
        if (feedback.JeObrisan) return "Na obrisan komentar se ne može odgovoriti.";

        var projekt = feedback.Projekt;
        if (projekt is null || projekt.JeObrisan) return "Projekt ne postoji.";
        if (!projekt.JeObjavljen) return "Projekt nije objavljen pa rasprava nije dostupna.";

        return null;
    }
}
