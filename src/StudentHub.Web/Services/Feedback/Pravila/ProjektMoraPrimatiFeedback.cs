using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Feedback.Pravila;

/// <summary>
/// Feedback se ostavlja samo na tudi, objavljen i neobrisan projekt.
/// Stranica obrisanog projekta vraca 404, ali POST ide izravno u servis pa se provjerava i ovdje.
/// </summary>
public class ProjektMoraPrimatiFeedback : IPraviloFeedbacka
{
    public async Task<string?> ProvjeriAsync(NoviFeedback p, int autorId, StudentHubDbContext db)
    {
        var projekt = await db.Projekti
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == p.ProjektId);

        if (projekt is null) return "Projekt ne postoji.";
        if (projekt.JeObrisan) return "Projekt je obrisan pa se na njega ne može ostaviti feedback.";
        if (!projekt.JeObjavljen) return "Projekt nije objavljen pa se na njega ne može ostaviti feedback.";
        if (projekt.VlasnikId == autorId) return "Na vlastiti projekt ne možeš ostaviti ocjenu.";

        return null;
    }
}
