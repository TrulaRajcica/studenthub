using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Racun;

/// <summary>
/// Stvaranje korisnickog racuna. Ranije je ova logika zivjela u RacunController (baza, hashiranje,
/// normalizacija e-maila, hvatanje duplikata); sada kontroler samo prosljeduje obrazac (SRP, DIP).
/// </summary>
public class RegistracijaServis : IRegistracija
{
    private static readonly RezultatRacuna EmailVecPostoji =
        RezultatRacuna.Problem(nameof(PodaciRegistracije.Email), "Račun s ovom e-mail adresom već postoji.");

    private readonly StudentHubDbContext _db;
    private readonly IHashLozinke _hash;
    private readonly IProvjeraLozinke _lozinke;

    public RegistracijaServis(StudentHubDbContext db, IHashLozinke hash, IProvjeraLozinke lozinke)
    {
        _db = db;
        _hash = hash;
        _lozinke = lozinke;
    }

    public async Task<RezultatRacuna> RegistrirajAsync(PodaciRegistracije podaci)
    {
        // Obrazac vec provjerava lozinku u pregledniku, ali server nikad ne smije vjerovati klijentu.
        var greske = _lozinke.Provjeri(podaci.Lozinka);
        if (greske.Count > 0)
            return RezultatRacuna.Problem(nameof(PodaciRegistracije.Lozinka), greske[0]);

        var email = NormalizacijaEmaila.Normaliziraj(podaci.Email);

        if (await _db.Korisnici.AnyAsync(k => k.Email == email))
            return EmailVecPostoji;

        _db.Korisnici.Add(new Korisnik
        {
            Ime = podaci.Ime.Trim(),
            Prezime = podaci.Prezime.Trim(),
            Email = email,
            LozinkaHash = _hash.Hash(podaci.Lozinka),
            Uloga = UlogaKorisnika.Student   // uloga se nikad ne uzima iz obrasca
        });

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Dva istovremena zahtjeva s istim e-mailom: provjera iznad ih oba propusti,
            // a jedinstveni indeks u bazi odbije drugi.
            return EmailVecPostoji;
        }

        return RezultatRacuna.Ok;
    }
}
