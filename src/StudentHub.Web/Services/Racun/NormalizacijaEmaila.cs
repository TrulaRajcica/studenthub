namespace StudentHub.Web.Services.Racun;

/// <summary>
/// Jedini oblik u kojem se e-mail adresa pohranjuje i trazi. SQLite usporeduje tekst osjetljivo na
/// velika/mala slova, pa se svugdje (registracija, prijava, obnova lozinke) koristi ista normalizacija.
/// Cista funkcija bez stanja, zato je staticna i ne treba je ubrizgavati.
/// </summary>
public static class NormalizacijaEmaila
{
    public static string Normaliziraj(string? email) => (email ?? "").Trim().ToLowerInvariant();
}
