using StudentHub.Web.Data;
using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Suradnja.Ponude.Pravila;

/// <summary>
/// Kriterij prihvacanja TIM4-68: ponuda ide samo na OTVOREN oglas.
/// Popunjen oglas se tretira jednako kao zatvoren - mjesta vise nema.
/// </summary>
public class OglasMoraBitiOtvoren : IPraviloSlanja
{
    public string Polje => "";

    public Task<string?> ProvjeriAsync(Oglas oglas, int kandidatId, string poruka, StudentHubDbContext db)
    {
        if (oglas.Status != StatusOglasa.Otvoren)
            return Task.FromResult<string?>("Ovaj oglas više ne prima ponude.");

        return Task.FromResult<string?>(oglas.BrojSlobodnihMjesta <= 0
            ? "Na ovom oglasu više nema slobodnih mjesta."
            : null);
    }
}
