using StudentHub.Web.Data;
using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Suradnja.Ponude.Pravila;

/// <summary>
/// Kriterij prihvacanja TIM4-68: ponuda se salje na oglas TUDEG projekta.
/// Oslanja se na ucitan Projekt, sto jamci ugovor sucelja IPraviloSlanja.
/// </summary>
public class NeMozeNaVlastitiProjekt : IPraviloSlanja
{
    public string Polje => "";

    public Task<string?> ProvjeriAsync(Oglas oglas, int kandidatId, string poruka, StudentHubDbContext db) =>
        Task.FromResult<string?>(oglas.Projekt!.VlasnikId == kandidatId
            ? "Na vlastiti projekt ne možeš poslati ponudu."
            : null);
}
