using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Oglasi.Pravila;

/// <summary>Kriterij TIM4-52: oglas sadrzi broj mjesta. Gornja granica je zdravorazumska za studentski projekt.</summary>
public class BrojMjestaJeRazuman : IPraviloOglasa
{
    public const int Najvise = 20;

    public string Polje => "BrojMjesta";

    public Task<string?> ProvjeriAsync(NoviOglas p, int vlasnikId, StudentHubDbContext db) =>
        Task.FromResult<string?>(p.BrojMjesta is < 1 or > Najvise
            ? $"Broj mjesta mora biti između 1 i {Najvise}."
            : null);
}
