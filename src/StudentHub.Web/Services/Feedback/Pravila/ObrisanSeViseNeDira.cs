using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Feedback.Pravila;

/// <summary>
/// Vec obrisan feedback se ne ureduje niti brise drugi put. Bez ovoga bi dvostruki klik
/// na Obrisi dvaput pokrenuo izracun prosjeka, a izmjena bi vratila obrisani komentar na stranicu.
/// </summary>
public class ObrisanSeViseNeDira : IPraviloIzmjene
{
    public Task<string?> ProvjeriAsync(Models.Feedback feedback, int korisnikId, StudentHubDbContext db) =>
        Task.FromResult<string?>(feedback.JeObrisan ? "Ovaj komentar je već obrisan." : null);
}
