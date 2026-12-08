using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Vjestine;

/// <summary>Cita zajednicku listu vjestina iz baze. Jedini razlog za promjenu: nacin dohvata liste.</summary>
public class KatalogVjestinaServis : IKatalogVjestina
{
    private readonly StudentHubDbContext _db;

    public KatalogVjestinaServis(StudentHubDbContext db) => _db = db;

    public async Task<IReadOnlyList<VjestinaStavka>> SveAsync() =>
        await _db.Vjestine
            .AsNoTracking()
            .OrderBy(v => v.Naziv)
            .Select(v => new VjestinaStavka(v.Id, v.Naziv))
            .ToListAsync();
}
