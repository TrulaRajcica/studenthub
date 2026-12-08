using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Racun;

/// <summary>
/// Prijavna sesija korisnika: otvaranje, osvjezavanje i zatvaranje. Kontroleri ne znaju da je sesija
/// cookie ni koje podatke nosi (DIP); to je privatna stvar implementacije <see cref="CookieSesijaKorisnika"/>.
/// ITrenutniKorisnik cita tko je prijavljen, ovo sucelje mijenja stanje prijave.
/// </summary>
public interface ISesijaKorisnika
{
    /// <summary>Prijavljuje korisnika. Ponovni poziv s izmijenjenim korisnikom osvjezava podatke u sesiji.</summary>
    Task PrijaviAsync(Korisnik korisnik);

    Task OdjaviAsync();
}
