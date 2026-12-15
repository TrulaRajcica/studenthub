using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Suradnja.Ponude.Pravila;

/// <summary>
/// Kriterij prihvacanja TIM4-68: clan tima ne salje ponudu.
/// Clanstvo je na razini projekta, pa vrijedi za sve oglase tog projekta, ne samo za ovaj.
/// </summary>
public class ClanTimaNeSaljePonudu : IPraviloSlanja
{
    public string Polje => "";

    public async Task<string?> ProvjeriAsync(Oglas oglas, int kandidatId, string poruka, StudentHubDbContext db)
    {
        var vecJeClan = await db.ClanoviTima
            .AnyAsync(c => c.ProjektId == oglas.ProjektId && c.KorisnikId == kandidatId);

        return vecJeClan ? "Već si član tima na ovom projektu." : null;
    }
}
