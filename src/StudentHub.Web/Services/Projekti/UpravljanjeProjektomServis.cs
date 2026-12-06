using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Projekti.Status;

namespace StudentHub.Web.Services.Projekti;

/// <summary>
/// Promjena statusa, objava/povlacenje i brisanje projekta (TIM4-63).
/// Odvojeno od ProjektServisa jer unos projekta i upravljanje postojecim
/// projektom imaju razlicite razloge za promjenu (SRP).
/// Svaka operacija prvo provjerava vlasnistvo: tudji projekt se ponasa kao da ne postoji.
/// </summary>
public class UpravljanjeProjektomServis : IUpravljanjeProjektom
{
    private readonly StudentHubDbContext _db;
    private readonly IEnumerable<IPraviloStatusa> _pravila;

    public UpravljanjeProjektomServis(StudentHubDbContext db, IEnumerable<IPraviloStatusa> pravila)
    {
        _db = db;
        _pravila = pravila;
    }

    public async Task<RezultatProjekta> PromijeniStatusAsync(int projektId, int vlasnikId, StatusProjekta noviStatus)
    {
        var projekt = await MojAsync(projektId, vlasnikId);
        if (projekt is null) return NijeTvoj;

        var promjena = new PromjenaStatusa(projekt, noviStatus);
        foreach (var pravilo in _pravila)
        {
            var greska = pravilo.Provjeri(promjena);
            if (greska is not null) return RezultatProjekta.Problem("Status", greska);
        }

        projekt.Status = noviStatus;
        await _db.SaveChangesAsync();
        return RezultatProjekta.Ok(projekt.Id);
    }

    public async Task<RezultatProjekta> PostaviVidljivostAsync(int projektId, int vlasnikId, bool objavljen)
    {
        var projekt = await MojAsync(projektId, vlasnikId);
        if (projekt is null) return NijeTvoj;

        if (projekt.JeObjavljen == objavljen)
            return RezultatProjekta.Ok(projekt.Id);          // nema promjene, nema greske

        projekt.JeObjavljen = objavljen;
        projekt.DatumObjave = objavljen ? projekt.DatumObjave ?? DateTime.UtcNow : null;

        await _db.SaveChangesAsync();
        return RezultatProjekta.Ok(projekt.Id);
    }

    public async Task<RezultatProjekta> ObrisiAsync(int projektId, int vlasnikId)
    {
        var projekt = await MojAsync(projektId, vlasnikId);
        if (projekt is null) return NijeTvoj;

        // soft delete: zapis ostaje zbog feedbacka i povijesti, ali projekt nestaje s lista
        projekt.JeObrisan = true;
        projekt.JeObjavljen = false;

        await _db.SaveChangesAsync();
        return RezultatProjekta.Ok(projekt.Id);
    }

    private Task<Projekt?> MojAsync(int projektId, int vlasnikId) =>
        _db.Projekti.FirstOrDefaultAsync(p => p.Id == projektId
                                           && p.VlasnikId == vlasnikId
                                           && !p.JeObrisan);

    private static RezultatProjekta NijeTvoj =>
        RezultatProjekta.Problem("Projekt", "Projekt ne postoji ili nije tvoj.");
}
