using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Oglasi;

/// <summary>
/// Citanje oglasa. Odvojeno od objave (ISP): stranica koja samo prikazuje oglase
/// ne treba nijednu metodu koja ih stvara.
/// </summary>
public interface IOglasiCitanje
{
    /// <summary>Oglasi jednog projekta, najnoviji prvi.</summary>
    Task<IReadOnlyList<Oglas>> ZaProjektAsync(int projektId);

    /// <summary>Projekt koji korisnik smije uredivati, ili null ako nije njegov.</summary>
    Task<Projekt?> MojProjektAsync(int projektId, int vlasnikId);
}
