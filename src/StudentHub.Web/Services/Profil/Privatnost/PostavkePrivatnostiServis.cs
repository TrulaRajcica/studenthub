using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Profil.Privatnost;

/// <summary>Cuva razine vidljivosti. Ne zna tko sto smije vidjeti: to rade strategije.</summary>
public class PostavkePrivatnostiServis : IPostavkePrivatnosti
{
    private readonly StudentHubDbContext _db;
    private readonly IKatalogRazinaVidljivosti _katalog;

    public PostavkePrivatnostiServis(StudentHubDbContext db, IKatalogRazinaVidljivosti katalog)
    {
        _db = db;
        _katalog = katalog;
    }

    public Task<PostavkeVidljivosti?> DohvatiAsync(int korisnikId) =>
        _db.Korisnici
            .AsNoTracking()
            .Where(k => k.Id == korisnikId)
            .Select(k => new PostavkeVidljivosti(
                k.VidljivostProfila, k.VidljivostEmaila, k.VidljivostVjestina, k.VidljivostProjekata))
            .FirstOrDefaultAsync();

    public async Task<RezultatProfila> SpremiAsync(int korisnikId, PostavkeVidljivosti postavke)
    {
        // Enum se moze izvana postaviti na bilo koju brojku, pa razinu provjeravamo prema katalogu.
        foreach (var dio in Enum.GetValues<DioProfila>())
            if (!_katalog.JePoznata(postavke.Razina(dio)))
                return RezultatProfila.Problem("Odabrana je nepoznata razina vidljivosti.");

        var korisnik = await _db.Korisnici.FirstOrDefaultAsync(k => k.Id == korisnikId);
        if (korisnik is null) return RezultatProfila.Problem("Korisnik ne postoji.");

        korisnik.VidljivostProfila = postavke.Profil;
        korisnik.VidljivostEmaila = postavke.Email;
        korisnik.VidljivostVjestina = postavke.Vjestine;
        korisnik.VidljivostProjekata = postavke.Projekti;

        await _db.SaveChangesAsync();
        return RezultatProfila.Ok;
    }
}
