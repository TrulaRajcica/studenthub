using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Profil.Privatnost.Prikaz;
using StudentHub.Web.Services.Profil.Privatnost.Strategije;
using StudentHub.Web.Services.Vjestine;

namespace StudentHub.Web.Services.Profil.Privatnost;

/// <summary>
/// Spaja sva tri obrasca: strategija odlucuje smije li gledatelj vidjeti dio, a ako ne smije,
/// profil se omotava odgovarajucim dekoratorom. Koriste ga pregled profila i pretraga,
/// pa pravila vidljivosti postoje na jednom mjestu.
/// </summary>
public interface ISastavljacPrikaza
{
    Task<RezultatPregleda> SastaviAsync(Korisnik korisnik, int? gledateljId);
}

public class SastavljacPrikaza : ISastavljacPrikaza
{
    private readonly StudentHubDbContext _db;
    private readonly IVjestineKorisnikaCitanje _vjestine;
    private readonly IProvjeraVidljivosti _provjera;
    private readonly IProvjeraSuradnje _suradnje;

    public SastavljacPrikaza(
        StudentHubDbContext db,
        IVjestineKorisnikaCitanje vjestine,
        IProvjeraVidljivosti provjera,
        IProvjeraSuradnje suradnje)
    {
        _db = db;
        _vjestine = vjestine;
        _provjera = provjera;
        _suradnje = suradnje;
    }

    public async Task<RezultatPregleda> SastaviAsync(Korisnik korisnik, int? gledateljId)
    {
        var jeVlasnik = gledateljId == korisnik.Id;
        var razine = new[]
        {
            korisnik.VidljivostProfila, korisnik.VidljivostEmaila,
            korisnik.VidljivostVjestina, korisnik.VidljivostProjekata
        };

        // Suradnju provjeravamo tek kad je neka razina "samo suradnici": inace je upit suvisan.
        var dijeliProjekt = gledateljId is int g && !jeVlasnik && razine.Contains(RazinaVidljivosti.SamoSuradnici)
            && await _suradnje.SuSuradniciAsync(g, korisnik.Id);

        var kontekst = new KontekstGledanja(korisnik.Id, gledateljId, dijeliProjekt);

        // Vlasnik uvijek vidi sve svoje, bez obzira na razine.
        bool Smije(RazinaVidljivosti razina) => jeVlasnik || _provjera.Smije(razina, kontekst);

        if (!Smije(korisnik.VidljivostProfila))
        {
            return RezultatPregleda.Bez(
                gledateljId is null && korisnik.VidljivostProfila == RazinaVidljivosti.SamoPrijavljeni
                    ? StatusPregleda.ZahtijevaPrijavu
                    : StatusPregleda.Nedostupan);
        }

        IPrikazProfila prikaz = new OsnovniPrikazProfila(
            new PodaciProfila(korisnik.Id, korisnik.Ime, korisnik.Prezime, korisnik.Email,
                korisnik.Biografija, korisnik.ProfilnaSlikaUrl, korisnik.DatumRegistracije),
            (await _vjestine.DohvatiAsync(korisnik.Id)).Odabrane.Select(v => v.Naziv).ToList(),
            await DohvatiProjekteAsync(korisnik.Id));

        // Svaka postavka koja gledatelju zatvara dio dodaje jedan omotac; kombinacije nastaju slaganjem.
        if (!Smije(korisnik.VidljivostEmaila)) prikaz = new SakrijEmail(prikaz);
        if (!Smije(korisnik.VidljivostVjestina)) prikaz = new SakrijVjestine(prikaz);
        if (!Smije(korisnik.VidljivostProjekata)) prikaz = new SakrijProjekte(prikaz);

        return new RezultatPregleda(StatusPregleda.Ok, prikaz);
    }

    private async Task<IReadOnlyList<ProjektSazetak>> DohvatiProjekteAsync(int vlasnikId) =>
        await _db.Projekti
            .AsNoTracking()
            .Where(p => p.VlasnikId == vlasnikId && p.JeObjavljen && !p.JeObrisan)
            .OrderBy(p => p.Naziv)
            .Select(p => new ProjektSazetak(p.Id, p.Naziv))
            .ToListAsync();
}
