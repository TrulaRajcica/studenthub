using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Racun;

/// <summary>
/// Utvrdjuje je li par e-mail/lozinka ispravan. Ovdje ide i buduca provjera blokiranog korisnika
/// (kriterij TIM4-137), kad Korisnik dobije polje za blokadu.
/// </summary>
public class AutentifikacijaServis : IAutentifikacija
{
    private readonly StudentHubDbContext _db;
    private readonly IHashLozinke _hash;

    public AutentifikacijaServis(StudentHubDbContext db, IHashLozinke hash)
    {
        _db = db;
        _hash = hash;
    }

    public async Task<Korisnik?> ProvjeriAsync(string email, string lozinka)
    {
        var normaliziran = NormalizacijaEmaila.Normaliziraj(email);
        var korisnik = await _db.Korisnici.FirstOrDefaultAsync(k => k.Email == normaliziran);

        // Lozinku provjeravamo uvijek, cak i kad korisnik ne postoji: bcrypt je namjerno spor, pa bi se
        // inace po vremenu odgovora moglo saznati koji su e-mailovi registrirani.
        var tocna = _hash.Provjeri(lozinka, korisnik?.LozinkaHash ?? _hash.HashKojiNikomeNePripada);

        return korisnik is not null && tocna ? korisnik : null;
    }
}
