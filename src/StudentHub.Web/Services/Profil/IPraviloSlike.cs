namespace StudentHub.Web.Services.Profil;

/// <summary>
/// Slika koju korisnik pokusava postaviti. Zaglavlje su prvi bajtovi stvarnog sadrzaja,
/// pa pravila mogu provjeriti sto datoteka zaista jest, a ne samo kako se zove.
/// Bez ovisnosti o ASP.NET tipovima (IFormFile), pa se pravila testiraju bez web okruzenja.
/// </summary>
public record PredlozenaSlika(string Naziv, long Velicina, ReadOnlyMemory<byte> Zaglavlje);

/// <summary>
/// Jedno ogranicenje nad profilnom slikom (TIM4-6: "format i velicina slike se validiraju").
/// Vraca null ako je sve u redu, inace poruku za korisnika. Novo ogranicenje = nova klasa
/// i jedan redak u Program.cs, ProfilnaSlikaServis se ne mijenja (OCP).
/// Namjerno nije isto sto i IPraviloDatoteke iz materijala: te granice su drukcije (50 MB,
/// ne gleda sadrzaj), a avatar ne smije naslijediti ogranicenja demonstracijskih materijala.
/// </summary>
public interface IPraviloSlike
{
    string? Provjeri(PredlozenaSlika slika);
}
