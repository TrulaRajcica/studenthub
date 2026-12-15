using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Profil.Privatnost;

public class PregledProfilaServis : IPregledProfila
{
    private readonly StudentHubDbContext _db;
    private readonly ISastavljacPrikaza _sastavljac;

    public PregledProfilaServis(StudentHubDbContext db, ISastavljacPrikaza sastavljac)
    {
        _db = db;
        _sastavljac = sastavljac;
    }

    public async Task<RezultatPregleda> PregledajAsync(int profilId, int? gledateljId)
    {
        var korisnik = await _db.Korisnici.AsNoTracking().FirstOrDefaultAsync(k => k.Id == profilId);
        if (korisnik is null) return RezultatPregleda.Bez(StatusPregleda.NijePronadjen);

        return await _sastavljac.SastaviAsync(korisnik, gledateljId);
    }
}
