using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Oglasi.Pravila;

namespace StudentHub.Web.Services.Oglasi;

/// <summary>
/// Jedina odgovornost: objava oglasa za suradnika (TIM4-52).
///
/// Servis ne zna koja pravila vrijede - dobiva ih kao kolekciju sucelja kroz konstruktor (DIP),
/// pa dodavanje pravila ne mijenja nijedan redak ove klase (OCP).
/// </summary>
public class OglasiPisanjeServis : IOglasiPisanje
{
    private readonly StudentHubDbContext _db;
    private readonly IEnumerable<IPraviloOglasa> _pravila;

    public OglasiPisanjeServis(StudentHubDbContext db, IEnumerable<IPraviloOglasa> pravila)
    {
        _db = db;
        _pravila = pravila;
    }

    public async Task<RezultatOglasa> ObjaviAsync(NoviOglas podaci, int vlasnikId)
    {
        foreach (var pravilo in _pravila)
        {
            var greska = await pravilo.ProvjeriAsync(podaci, vlasnikId, _db);
            if (greska is not null) return RezultatOglasa.Problem(pravilo.Polje, greska);
        }

        var oglas = new Oglas
        {
            ProjektId = podaci.ProjektId,
            NazivUloge = podaci.NazivUloge.Trim(),
            Opis = podaci.Opis.Trim(),
            BrojMjesta = podaci.BrojMjesta,

            // Kriterij prihvacanja: broj slobodnih mjesta inicijalno je jednak broju mjesta.
            // Ne dolazi iz obrasca, nego se izvodi ovdje, da ga korisnik ne moze poslati krivog.
            BrojSlobodnihMjesta = podaci.BrojMjesta,

            Status = StatusOglasa.Otvoren,
            DatumObjave = DateTime.UtcNow
        };

        foreach (var vjestinaId in podaci.VjestinaIds.Distinct())
            oglas.TrazeneVjestine.Add(new OglasVjestina { VjestinaId = vjestinaId });

        _db.Oglasi.Add(oglas);
        await _db.SaveChangesAsync();

        return RezultatOglasa.Ok(oglas.Id);
    }
}
