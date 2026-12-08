using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Profil;

/// <summary>
/// Mijenja ime, prezime i biografiju. Ne zna nista o slici, lozinci ni prijavi:
/// svaka od tih tema ima vlastiti servis i vlastiti razlog za promjenu (SRP).
/// </summary>
public class UredivanjeProfilaServis : IUredivanjeProfila
{
    private readonly StudentHubDbContext _db;

    public UredivanjeProfilaServis(StudentHubDbContext db) => _db = db;

    public async Task<RezultatProfila> SpremiAsync(int korisnikId, IzmjenaProfila izmjena)
    {
        var ime = (izmjena.Ime ?? "").Trim();
        var prezime = (izmjena.Prezime ?? "").Trim();
        var biografija = string.IsNullOrWhiteSpace(izmjena.Biografija) ? null : izmjena.Biografija.Trim();

        if (ime.Length == 0) return RezultatProfila.Problem("Unesite ime.");
        if (prezime.Length == 0) return RezultatProfila.Problem("Unesite prezime.");
        if (ime.Length > ProfilGranice.Ime)
            return RezultatProfila.Problem($"Ime može imati najviše {ProfilGranice.Ime} znakova.");
        if (prezime.Length > ProfilGranice.Prezime)
            return RezultatProfila.Problem($"Prezime može imati najviše {ProfilGranice.Prezime} znakova.");
        if (biografija is not null && biografija.Length > ProfilGranice.Biografija)
            return RezultatProfila.Problem($"Biografija može imati najviše {ProfilGranice.Biografija} znakova.");

        var korisnik = await _db.Korisnici.FirstOrDefaultAsync(k => k.Id == korisnikId);
        if (korisnik is null) return RezultatProfila.Problem("Korisnik ne postoji.");

        korisnik.Ime = ime;
        korisnik.Prezime = prezime;
        korisnik.Biografija = biografija;

        await _db.SaveChangesAsync();
        return RezultatProfila.Ok;
    }
}
