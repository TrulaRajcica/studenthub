using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Vjestine;

/// <summary>
/// Vjestine jednog korisnika (TIM4-59, TIM4-72): citanje i spremanje u veznu tablicu KorisnikVjestine.
/// Ne zna sto su valjane vjestine (to govore pravila) ni koja je lista vjestina (IKatalogVjestina).
/// Isti obrazac kao ProjektServis: jedna klasa, dva uska sucelja, ovisnici vide samo ono sto trebaju.
/// </summary>
public class VjestineKorisnikaServis : IVjestineKorisnikaCitanje, IVjestineKorisnikaUredivanje
{
    private readonly StudentHubDbContext _db;
    private readonly IEnumerable<IPraviloOdabiraVjestina> _pravila;

    public VjestineKorisnikaServis(StudentHubDbContext db, IEnumerable<IPraviloOdabiraVjestina> pravila)
    {
        _db = db;
        _pravila = pravila;
    }

    public async Task<SazetakVjestina> DohvatiAsync(int korisnikId)
    {
        var odabrane = await _db.KorisnikVjestine
            .AsNoTracking()
            .Where(kv => kv.KorisnikId == korisnikId)
            .OrderBy(kv => kv.Vjestina!.Naziv)
            .Select(kv => new VjestinaStavka(kv.VjestinaId, kv.Vjestina!.Naziv))
            .ToListAsync();

        return new SazetakVjestina(odabrane);
    }

    public async Task<RezultatVjestina> SpremiAsync(int korisnikId, IReadOnlyCollection<int> vjestinaIds)
    {
        if (!await _db.Korisnici.AnyAsync(k => k.Id == korisnikId))
            return RezultatVjestina.Problem("Korisnik ne postoji.");

        var trazene = vjestinaIds.ToHashSet();   // duplikati iz zahtjeva nestaju ovdje

        foreach (var pravilo in _pravila)
        {
            var greska = await pravilo.ProvjeriAsync(new OdabirVjestina(korisnikId, trazene));
            if (greska is not null) return RezultatVjestina.Problem(greska);
        }

        var postojece = await _db.KorisnikVjestine
            .Where(kv => kv.KorisnikId == korisnikId)
            .ToListAsync();

        // uklanjamo ono sto je izostavljeno, dodajemo ono sto je novo, ostalo ne diramo
        _db.KorisnikVjestine.RemoveRange(postojece.Where(kv => !trazene.Contains(kv.VjestinaId)));

        var vecPostoje = postojece.Select(kv => kv.VjestinaId).ToHashSet();
        foreach (var id in trazene.Where(id => !vecPostoje.Contains(id)))
            _db.KorisnikVjestine.Add(new KorisnikVjestina { KorisnikId = korisnikId, VjestinaId = id });

        await _db.SaveChangesAsync();
        return RezultatVjestina.Ok;
    }
}
