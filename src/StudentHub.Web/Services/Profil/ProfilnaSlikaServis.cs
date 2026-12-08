using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Services.Pohrana;

namespace StudentHub.Web.Services.Profil;

/// <summary>
/// Postavljanje i uklanjanje profilne slike. Servis ne zna kako se datoteka fizicki sprema
/// (IPohranaDatoteka) ni koja ogranicenja vrijede (IPraviloSlike): oboje dobiva izvana (DIP, OCP).
/// </summary>
public class ProfilnaSlikaServis : IProfilnaSlika
{
    private const string Mapa = "profilne-slike";
    private const int DuljinaZaglavlja = 16;

    // Tvrda granica citanja zastita je memorije, nije poslovno pravilo: stvarnu granicu
    // (2 MB) odredjuje pravilo NajviseDvaMbSlike. Ovdje samo odbijamo ono sto je ocito prevelika.
    private const long TvrdaGranicaCitanja = 10L * 1024 * 1024;

    private readonly StudentHubDbContext _db;
    private readonly IPohranaDatoteka _pohrana;
    private readonly IEnumerable<IPraviloSlike> _pravila;

    public ProfilnaSlikaServis(StudentHubDbContext db, IPohranaDatoteka pohrana, IEnumerable<IPraviloSlike> pravila)
    {
        _db = db;
        _pohrana = pohrana;
        _pravila = pravila;
    }

    public async Task<RezultatProfila> PostaviAsync(int korisnikId, Stream sadrzaj, string naziv)
    {
        var korisnik = await _db.Korisnici.FirstOrDefaultAsync(k => k.Id == korisnikId);
        if (korisnik is null) return RezultatProfila.Problem("Korisnik ne postoji.");

        // Velicinu mjerimo na stvarnom sadrzaju, a ne vjerujemo zaglavlju koje je poslao preglednik.
        using var memorija = new MemoryStream();
        var spremnik = new byte[81920];
        int procitano;
        while ((procitano = await sadrzaj.ReadAsync(spremnik)) > 0)
        {
            await memorija.WriteAsync(spremnik.AsMemory(0, procitano));
            if (memorija.Length > TvrdaGranicaCitanja)
                return RezultatProfila.Problem("Slika je prevelika.");
        }

        var zaglavlje = memorija.GetBuffer().AsMemory(0, (int)Math.Min(memorija.Length, DuljinaZaglavlja));
        var predlozena = new PredlozenaSlika(naziv, memorija.Length, zaglavlje);

        foreach (var pravilo in _pravila)
        {
            var greska = pravilo.Provjeri(predlozena);
            if (greska is not null) return RezultatProfila.Problem(greska);
        }

        memorija.Position = 0;
        var staraSlika = korisnik.ProfilnaSlikaUrl;
        var spremljena = await _pohrana.SpremiAsync(memorija, naziv, Mapa);

        korisnik.ProfilnaSlikaUrl = spremljena.Url;
        try
        {
            await _db.SaveChangesAsync();
        }
        catch
        {
            await _pohrana.ObrisiAsync(spremljena.Url);   // ne ostavljamo datoteku bez zapisa u bazi
            throw;
        }

        if (staraSlika is not null)
            await _pohrana.ObrisiAsync(staraSlika);

        return RezultatProfila.Ok;
    }

    public async Task<RezultatProfila> UkloniAsync(int korisnikId)
    {
        var korisnik = await _db.Korisnici.FirstOrDefaultAsync(k => k.Id == korisnikId);
        if (korisnik is null) return RezultatProfila.Problem("Korisnik ne postoji.");

        var staraSlika = korisnik.ProfilnaSlikaUrl;
        if (staraSlika is null) return RezultatProfila.Ok;

        korisnik.ProfilnaSlikaUrl = null;
        await _db.SaveChangesAsync();
        await _pohrana.ObrisiAsync(staraSlika);

        return RezultatProfila.Ok;
    }
}
