namespace StudentHub.Web.Services.Profil;

/// <summary>Podaci profila za prikaz. Namjerno bez LozinkaHash i uloge: prikazu ne trebaju.</summary>
public record PodaciProfila(
    int Id,
    string Ime,
    string Prezime,
    string Email,
    string? Biografija,
    string? ProfilnaSlikaUrl,
    DateTime DatumRegistracije)
{
    public string PunoIme => $"{Ime} {Prezime}";

    /// <summary>Prva slova imena i prezimena, za prikaz kad korisnik nema profilnu sliku.</summary>
    public string Inicijali =>
        ((Ime.Length > 0 ? Ime[..1] : "") + (Prezime.Length > 0 ? Prezime[..1] : "")).ToUpperInvariant();
}

/// <summary>
/// Samo citanje profila. Odvojeno od <see cref="IUredivanjeProfila"/> i <see cref="IProfilnaSlika"/>
/// da prikaz profila ne ovisi o operacijama koje mijenjaju podatke (ISP).
/// </summary>
public interface IProfilCitanje
{
    Task<PodaciProfila?> DohvatiAsync(int korisnikId);
}
