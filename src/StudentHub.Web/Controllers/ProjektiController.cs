using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.Services;

namespace StudentHub.Web.Controllers;

public class ProjektiController : Controller
{
    private readonly StudentHubDbContext _db;
    private readonly FeedbackServis _feedback;
    private readonly ITrenutniKorisnik _korisnik;

    /// <summary>Broj projekata po stranici (TIM4-193), iz appsettings.json -> Projekti:PoStranici.</summary>
    private readonly int _poStranici;

    public ProjektiController(StudentHubDbContext db, FeedbackServis feedback,
                              ITrenutniKorisnik korisnik, IConfiguration konfiguracija)
    {
        _db = db;
        _feedback = feedback;
        _korisnik = korisnik;
        _poStranici = Math.Max(1, konfiguracija.GetValue("Projekti:PoStranici", 12));
    }

    // GET /Projekti

    public async Task<IActionResult> Index(int stranica = 1)
    {
        if (stranica < 1) stranica = 1;

        var upit = _db.Projekti
            .AsNoTracking()
            .Where(p => p.JeObjavljen && !p.JeObrisan);   // ni skice ni obrisani projekti

        var ukupno = await upit.CountAsync();
        var zadnja = Math.Max(1, (int)Math.Ceiling(ukupno / (double)_poStranici));
        if (stranica > zadnja) stranica = zadnja;

        var projekti = await upit
            .Include(p => p.Vlasnik)
            .Include(p => p.Kategorija)
            .Include(p => p.Tagovi).ThenInclude(pt => pt.Tag)
            .OrderByDescending(p => p.DatumObjave)
            .ThenByDescending(p => p.Id)   // DatumObjave je nullable, Id jamci stabilan redoslijed
            .Skip((stranica - 1) * _poStranici)
            .Take(_poStranici)
            .ToListAsync();

        ViewData["Stranica"] = stranica;
        ViewData["ZadnjaStranica"] = zadnja;
        ViewData["Ukupno"] = ukupno;

        return View(projekti);
    }

    // GET /Projekti/Detalji/5
    public async Task<IActionResult> Detalji(int id, int? ocjena)
    {
        var projekt = await _db.Projekti
            .Include(p => p.Vlasnik)
            .Include(p => p.Kategorija)
            .Include(p => p.Tagovi).ThenInclude(pt => pt.Tag)
            .Include(p => p.Tehnologije).ThenInclude(pt => pt.Tehnologija)
            .Include(p => p.Materijali.OrderBy(m => m.Redoslijed))
            .FirstOrDefaultAsync(p => p.Id == id && !p.JeObrisan);

        if (projekt is null)
            return NotFound();

        // Skice nisu javne. Dok prijava (TIM4-137) nije gotova, nitko ne moze
        // dokazati da je vlasnik, pa se neobjavljeni projekt ne prikazuje nikome.
        if (!projekt.JeObjavljen)
            return NotFound();

        // TIM4-167: brojac pregleda. Jedna ciljana naredba umjesto ucitavanja
        // i spremanja cijelog entiteta.
        await _db.Projekti
            .Where(p => p.Id == id)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.BrojPregleda, p => p.BrojPregleda + 1));

        projekt.BrojPregleda += 1;   // da se povecanje odmah vidi na stranici

        // TIM4-187, TIM4-168: feedback se prikazuje na samoj stranici projekta,
        // ne na zasebnoj ruti. Partiali dolaze iz TIM4-41.
        ViewData["Feedback"] = await _feedback.DohvatiZaProjektAsync(id, _korisnik.Id, ocjena);

        return View(projekt);
    }
}
