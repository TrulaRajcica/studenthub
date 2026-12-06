using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Projekti.Pravila;

namespace StudentHub.Web.Services.Projekti;

/// <summary>
/// Sva poslovna logika nad projektima na jednom mjestu (SRP).
/// Kontroler nakon ovoga samo prima zahtjev, zove servis i bira pogled.
/// Pravila stizu izvana kao kolekcija, pa se novo pravilo dodaje bez diranja
/// ovog razreda (OCP).
/// </summary>
public class ProjektServis : IProjektCitanje, IProjektPisanje
{
    private readonly StudentHubDbContext _db;
    private readonly IEnumerable<IPraviloProjekta> _pravila;

    public ProjektServis(StudentHubDbContext db, IEnumerable<IPraviloProjekta> pravila)
    {
        _db = db;
        _pravila = pravila;
    }

    // ---------- citanje ----------

    private IQueryable<Projekt> Javni =>
        _db.Projekti.Where(p => p.JeObjavljen && !p.JeObrisan);

    public Task<int> BrojObjavljenihAsync() => Javni.CountAsync();

    public async Task<IReadOnlyList<Projekt>> DohvatiObjavljeneAsync(int stranica, int poStranici) =>
        await Javni
            .AsNoTracking()
            .Include(p => p.Vlasnik)
            .Include(p => p.Kategorija)
            .Include(p => p.Tagovi).ThenInclude(pt => pt.Tag)
            .OrderByDescending(p => p.DatumObjave)
            .ThenByDescending(p => p.Id)
            .Skip((stranica - 1) * poStranici)
            .Take(poStranici)
            .ToListAsync();

    public Task<Projekt?> DohvatiJavniAsync(int id) =>
        Javni
            .Include(p => p.Vlasnik)
            .Include(p => p.Kategorija)
            .Include(p => p.Tagovi).ThenInclude(pt => pt.Tag)
            .Include(p => p.Tehnologije).ThenInclude(pt => pt.Tehnologija)
            .Include(p => p.Materijali.OrderBy(m => m.Redoslijed))
            .FirstOrDefaultAsync(p => p.Id == id);

    public Task PovecajBrojPregledaAsync(int id) =>
        _db.Projekti
            .Where(p => p.Id == id)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.BrojPregleda, p => p.BrojPregleda + 1));

    // ---------- pisanje ----------

    public async Task<RezultatProjekta> StvoriAsync(NoviProjekt podaci, int vlasnikId)
    {
        foreach (var pravilo in _pravila)
        {
            var greska = await pravilo.ProvjeriAsync(podaci, vlasnikId, _db);
            if (greska is not null)
                return RezultatProjekta.Problem(pravilo.Polje, greska);
        }

        var projekt = new Projekt
        {
            Naziv = podaci.Naziv.Trim(),
            Opis = podaci.Opis.Trim(),
            KategorijaId = podaci.KategorijaId,
            VlasnikId = vlasnikId,
            Status = StatusProjekta.UIzradi,
            JeObjavljen = podaci.Objavi,
            DatumKreiranja = DateTime.UtcNow,
            DatumObjave = podaci.Objavi ? DateTime.UtcNow : null
        };

        _db.Projekti.Add(projekt);
        await _db.SaveChangesAsync();

        return RezultatProjekta.Ok(projekt.Id);
    }
}
