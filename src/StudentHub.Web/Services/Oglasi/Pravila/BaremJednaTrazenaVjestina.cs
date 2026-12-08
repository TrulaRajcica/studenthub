using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Oglasi.Pravila;

/// <summary>
/// Kriterij TIM4-52: oglas sadrzi trazene vjestine. Bez barem jedne oglas nikome
/// ne govori koga projekt trazi, pa ne bi imao svrhu.
/// </summary>
public class BaremJednaTrazenaVjestina : IPraviloOglasa
{
    public string Polje => "VjestinaIds";

    public Task<string?> ProvjeriAsync(NoviOglas p, int vlasnikId, StudentHubDbContext db) =>
        Task.FromResult<string?>(p.VjestinaIds.Count == 0
            ? "Odaberi barem jednu traženu vještinu."
            : null);
}
