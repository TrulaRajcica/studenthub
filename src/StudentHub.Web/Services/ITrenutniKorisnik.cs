using StudentHub.Web.Models;

namespace StudentHub.Web.Services;

/// <summary>
/// Tko je trenutno prijavljen korisnik. Implementacija: ClaimsTrenutniKorisnik (cita prijavni cookie).
/// </summary>
public interface ITrenutniKorisnik
{
    /// <summary>Id prijavljenog korisnika, ili null ako nitko nije prijavljen.</summary>
    int? Id { get; }

    bool JePrijavljen => Id.HasValue;

    /// <summary>Cijeli zapis korisnika, ili null ako nitko nije prijavljen.</summary>
    Task<Korisnik?> DohvatiAsync();
}
