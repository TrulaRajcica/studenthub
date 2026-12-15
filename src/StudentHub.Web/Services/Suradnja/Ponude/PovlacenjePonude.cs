using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Suradnja.Ponude.Obavijesti;
using StudentHub.Web.Services.Suradnja.Ponude.Pravila;

namespace StudentHub.Web.Services.Suradnja.Ponude;

/// <summary>
/// Drugi podrazred: povlacenje vlastite ponude (TIM4-68, TIM4-70).
/// Isti kostur, druga dva koraka - i zato vlasnik dobiva obavijest bez ijednog retka
/// koji bi se ponavljao iz slanja.
/// </summary>
public class PovlacenjePonude : ObradaPonude
{
    private readonly IEnumerable<IPraviloPovlacenja> _pravila;

    public PovlacenjePonude(StudentHubDbContext db,
                            ObavjestavacVlasnika obavjestavac,
                            IEnumerable<IPraviloPovlacenja> pravila) : base(db, obavjestavac) =>
        _pravila = pravila;

    /// <summary>Citljiv ulaz za kontroler; kostur je i dalje ObradiAsync.</summary>
    public Task<RezultatPonude> PovuciAsync(int ponudaId, int kandidatId) =>
        ObradiAsync(new ZahtjevPonude(ponudaId, kandidatId));

    protected override async Task<PripremaPonude> PripremiAsync(ZahtjevPonude zahtjev)
    {
        var ponuda = await Db.Ponude
            .Include(p => p.Kandidat)
            .Include(p => p.Oglas!).ThenInclude(o => o.Projekt!).ThenInclude(p => p.Vlasnik)
            .FirstOrDefaultAsync(p => p.Id == zahtjev.CiljId);

        // Tuda ponuda se ponasa kao da ne postoji, da se iz poruke ne moze iscitati tko je gdje poslao ponudu.
        if (ponuda is null || ponuda.KandidatId != zahtjev.KorisnikId)
            return PripremaPonude.Problem("", "Ponuda ne postoji ili nije tvoja.");

        foreach (var pravilo in _pravila)
        {
            var greska = await pravilo.ProvjeriAsync(ponuda, zahtjev.KorisnikId);
            if (greska is not null) return PripremaPonude.Problem("", greska);
        }

        if (ponuda.Oglas?.Projekt?.Vlasnik is null || ponuda.Kandidat is null)
            return PripremaPonude.Problem("", "Oglas ne postoji.");

        return PripremaPonude.Spremno(ponuda, new ObavijestVlasniku(
            DogadajPonude.Povucena,
            ponuda.Oglas.Projekt.Vlasnik.Email,
            ponuda.Oglas.Projekt.Vlasnik.Ime,
            $"{ponuda.Kandidat.Ime} {ponuda.Kandidat.Prezime}".Trim(),
            ponuda.Oglas.Projekt.Naziv,
            ponuda.Oglas.NazivUloge,
            ponuda.Oglas.ProjektId,
            null));
    }

    protected override void PrimijeniPromjenu(Ponuda ponuda)
    {
        ponuda.Status = StatusPonude.Povucena;
        ponuda.DatumOdluke = DateTime.UtcNow;
    }
}
