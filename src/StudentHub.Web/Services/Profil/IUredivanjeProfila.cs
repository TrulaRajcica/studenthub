namespace StudentHub.Web.Services.Profil;

/// <summary>Osobni podaci koje korisnik smije promijeniti. E-mail i uloga namjerno nisu ovdje.</summary>
public record IzmjenaProfila(string Ime, string Prezime, string? Biografija);

/// <summary>Uredivanje osobnih podataka profila (TIM4-6).</summary>
public interface IUredivanjeProfila
{
    Task<RezultatProfila> SpremiAsync(int korisnikId, IzmjenaProfila izmjena);
}
