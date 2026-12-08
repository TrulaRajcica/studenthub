using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Feedback.Pravila;

/// <summary>
/// Kriterij prihvacanja TIM4-144: samo autor ureduje ili brise svoj feedback.
/// Ni vlasnik projekta ni administrator ne diraju tudi komentar.
/// </summary>
public class SamoAutorSmijeMijenjati : IPraviloIzmjene
{
    public Task<string?> ProvjeriAsync(Models.Feedback feedback, int korisnikId, StudentHubDbContext db) =>
        Task.FromResult<string?>(feedback.AutorId == korisnikId
            ? null
            : "Možeš uređivati i brisati samo vlastiti komentar.");
}
