using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Oglasi;

/// <summary>Jedina odgovornost: dohvat oglasa i projekta za prikaz. Ne mijenja nista.</summary>
public class OglasiCitanjeServis : IOglasiCitanje
{
    private readonly StudentHubDbContext _db;

    public OglasiCitanjeServis(StudentHubDbContext db) => _db = db;

    public async Task<IReadOnlyList<Oglas>> ZaProjektAsync(int projektId) =>
        await _db.Oglasi
            .AsNoTracking()
            .Where(o => o.ProjektId == projektId)
            .Include(o => o.TrazeneVjestine).ThenInclude(ov => ov.Vjestina)
            .OrderByDescending(o => o.DatumObjave)
            .ThenByDescending(o => o.Id)
            .ToListAsync();

    public Task<Projekt?> MojProjektAsync(int projektId, int vlasnikId) =>
        _db.Projekti
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == projektId && p.VlasnikId == vlasnikId && !p.JeObrisan);
}
