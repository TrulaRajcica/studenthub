using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Suradnja.Ponude.Obavijesti;
using StudentHub.Web.Services.Suradnja.Ponude.Pravila;

namespace StudentHub.Web.Services.Suradnja.Ponude;

/// <summary>
/// Prvi podrazred: slanje nove ponude na oglas (TIM4-68, TIM4-70).
/// Popunjava dva koraka kostura, redoslijed ne dira.
/// </summary>
public class SlanjePonude : ObradaPonude
{
    private readonly IEnumerable<IPraviloSlanja> _pravila;

    public SlanjePonude(StudentHubDbContext db,
                        ObavjestavacVlasnika obavjestavac,
                        IEnumerable<IPraviloSlanja> pravila) : base(db, obavjestavac) =>
        _pravila = pravila;

    /// <summary>Citljiv ulaz za kontroler; kostur je i dalje ObradiAsync.</summary>
    public Task<RezultatPonude> PosaljiAsync(int oglasId, int kandidatId, string poruka) =>
        ObradiAsync(new ZahtjevPonude(oglasId, kandidatId, poruka));

    protected override async Task<PripremaPonude> PripremiAsync(ZahtjevPonude zahtjev)
    {
        // Projekt i vlasnik se ucitavaju ovdje: pravila racunaju na ucitan Projekt,
        // a vlasnikovo ime i adresa trebaju za obavijest.
        var oglas = await Db.Oglasi
            .Include(o => o.Projekt!).ThenInclude(p => p.Vlasnik)
            .FirstOrDefaultAsync(o => o.Id == zahtjev.CiljId);

        if (oglas?.Projekt?.Vlasnik is null)
            return PripremaPonude.Problem("", "Oglas ne postoji.");

        var poruka = zahtjev.Poruka?.Trim() ?? "";

        foreach (var pravilo in _pravila)
        {
            var greska = await pravilo.ProvjeriAsync(oglas, zahtjev.KorisnikId, poruka, Db);
            if (greska is not null) return PripremaPonude.Problem(pravilo.Polje, greska);
        }

        var kandidat = await Db.Korisnici.FirstOrDefaultAsync(k => k.Id == zahtjev.KorisnikId);
        if (kandidat is null) return PripremaPonude.Problem("", "Korisnik ne postoji.");

        var ponuda = new Ponuda
        {
            OglasId = oglas.Id,
            KandidatId = kandidat.Id,
            Poruka = poruka,
            Status = StatusPonude.NaCekanju,
            DatumSlanja = DateTime.UtcNow
        };

        return PripremaPonude.Spremno(ponuda, new ObavijestVlasniku(
            DogadajPonude.Poslana,
            oglas.Projekt.Vlasnik.Email,
            oglas.Projekt.Vlasnik.Ime,
            $"{kandidat.Ime} {kandidat.Prezime}".Trim(),
            oglas.Projekt.Naziv,
            oglas.NazivUloge,
            oglas.ProjektId,
            poruka));
    }

    protected override void PrimijeniPromjenu(Ponuda ponuda) => Db.Ponude.Add(ponuda);
}
