using StudentHub.Web.Data;
using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Suradnja.Ponude.Pravila;

/// <summary>Kriterij prihvacanja TIM4-68: ponuda se salje s popratnom porukom.</summary>
public class PorukaJeObavezna : IPraviloSlanja
{
    public const int NajviseZnakova = 1000;

    public string Polje => "Poruka";

    public Task<string?> ProvjeriAsync(Oglas oglas, int kandidatId, string poruka, StudentHubDbContext db)
    {
        if (string.IsNullOrWhiteSpace(poruka))
            return Task.FromResult<string?>("Napiši popratnu poruku uz ponudu.");

        return Task.FromResult<string?>(poruka.Trim().Length > NajviseZnakova
            ? $"Poruka smije imati najviše {NajviseZnakova} znakova."
            : null);
    }
}
