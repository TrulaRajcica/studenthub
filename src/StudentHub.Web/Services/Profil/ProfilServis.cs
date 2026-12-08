using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Profil;

/// <summary>Cita profil korisnika. Jedini razlog za promjenu: nacin dohvata podataka za prikaz.</summary>
public class ProfilServis : IProfilCitanje
{
    private readonly StudentHubDbContext _db;

    public ProfilServis(StudentHubDbContext db) => _db = db;

    public Task<PodaciProfila?> DohvatiAsync(int korisnikId) =>
        _db.Korisnici
            .AsNoTracking()
            .Where(k => k.Id == korisnikId)
            .Select(k => new PodaciProfila(
                k.Id, k.Ime, k.Prezime, k.Email, k.Biografija, k.ProfilnaSlikaUrl, k.DatumRegistracije))
            .FirstOrDefaultAsync();
}
