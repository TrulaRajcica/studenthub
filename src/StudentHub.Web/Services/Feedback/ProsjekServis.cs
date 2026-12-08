using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Feedback;

/// <summary>
/// Jedina odgovornost: prosjecna ocjena i broj ocjena projekta (TIM4-101, TIM4-102).
/// Obrisani feedback se ne broji (TIM4-144).
/// </summary>
public class ProsjekServis : IProsjekProjekta
{
    private readonly StudentHubDbContext _db;

    public ProsjekServis(StudentHubDbContext db) => _db = db;

    public async Task OsvjeziAsync(int projektId)
    {
        var projekt = await _db.Projekti.FirstOrDefaultAsync(p => p.Id == projektId);
        if (projekt is null) return;

        // Racuna se u bazi, jednim GROUP BY upitom, umjesto ucitavanjem svih feedbackova.
        var statistika = await _db.Feedbackovi
            .Where(f => f.ProjektId == projektId && !f.JeObrisan)
            .GroupBy(f => f.ProjektId)
            .Select(g => new { Broj = g.Count(), Prosjek = g.Average(f => (double)f.Ocjena) })
            .FirstOrDefaultAsync();

        if (statistika is null)
        {
            projekt.BrojOcjena = 0;
            projekt.ProsjecnaOcjena = null;
        }
        else
        {
            projekt.BrojOcjena = statistika.Broj;
            projekt.ProsjecnaOcjena = Math.Round((decimal)statistika.Prosjek, 2);
        }

        await _db.SaveChangesAsync();
    }
}
