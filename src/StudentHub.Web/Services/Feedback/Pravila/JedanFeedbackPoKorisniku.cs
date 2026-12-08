using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Feedback.Pravila;

/// <summary>
/// TIM4-100: jedan feedback po korisniku po projektu.
///
/// Obrisani se ne broje (TIM4-144): tko povuce svoj feedback, smije ostaviti novi.
/// Isto pravilo stoji i u bazi kao parcijalni jedinstveni indeks; ovdje je zato da korisnik
/// dobije razumljivu poruku umjesto greske baze.
/// </summary>
public class JedanFeedbackPoKorisniku : IPraviloFeedbacka
{
    public async Task<string?> ProvjeriAsync(NoviFeedback p, int autorId, StudentHubDbContext db)
    {
        var vec = await db.Feedbackovi
            .AnyAsync(f => f.ProjektId == p.ProjektId && f.AutorId == autorId && !f.JeObrisan);

        return vec ? "Ovaj projekt si već ocijenio - jedan feedback po korisniku." : null;
    }
}
