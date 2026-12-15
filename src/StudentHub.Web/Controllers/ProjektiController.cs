using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.Services;
using StudentHub.Web.Services.Feedback;
using StudentHub.Web.Services.Projekti;
using StudentHub.Web.Services.Projekti.Uredivanje;
using StudentHub.Web.Services.Suradnja.Ponude;
using StudentHub.Web.ViewModels;

namespace StudentHub.Web.Controllers;

/// <summary>
/// Projekti: lista, detalji i unos novog projekta.
/// Kontroler ne zna nista o bazi - radi iskljucivo kroz sucelja IProjektCitanje
/// i IProjektPisanje (DIP), pa se implementacija moze zamijeniti bez izmjene ovdje.
/// </summary>
public class ProjektiController : Controller
{
    private readonly IProjektCitanje _citanje;
    private readonly IProjektPisanje _pisanje;
    private readonly IUpravljanjeProjektom _upravljanje;
    private readonly IUredivanjeProjekta _uredivanje;   // TIM4-55: fasada nad pravilima, bazom i obavijestima
    private readonly IFeedbackCitanje _feedback;   // samo citanje: ovoj stranici pisanje ne treba (ISP)
    private readonly IPonudeCitanje _ponude;       // isto tako: stranica projekta oglase samo prikazuje (TIM4-68)
    private readonly ITrenutniKorisnik _korisnik;
    private readonly StudentHubDbContext _db;   // samo za sifrarnik kategorija u obrascu

    /// <summary>Broj projekata po stranici (TIM4-193), iz appsettings.json -> Projekti:PoStranici.</summary>
    private readonly int _poStranici;

    public ProjektiController(IProjektCitanje citanje, IProjektPisanje pisanje,
                              IUpravljanjeProjektom upravljanje,
                              IUredivanjeProjekta uredivanje,
                              IFeedbackCitanje feedback, IPonudeCitanje ponude,
                              ITrenutniKorisnik korisnik,
                              StudentHubDbContext db, IConfiguration konfiguracija)
    {
        _citanje = citanje;
        _pisanje = pisanje;
        _upravljanje = upravljanje;
        _uredivanje = uredivanje;
        _feedback = feedback;
        _ponude = ponude;
        _korisnik = korisnik;
        _db = db;
        _poStranici = Math.Max(1, konfiguracija.GetValue("Projekti:PoStranici", 12));
    }

    // GET /Projekti
    public async Task<IActionResult> Index(int stranica = 1)
    {
        if (stranica < 1) stranica = 1;

        var ukupno = await _citanje.BrojObjavljenihAsync();
        var zadnja = Math.Max(1, (int)Math.Ceiling(ukupno / (double)_poStranici));
        if (stranica > zadnja) stranica = zadnja;

        ViewData["Stranica"] = stranica;
        ViewData["ZadnjaStranica"] = zadnja;
        ViewData["Ukupno"] = ukupno;

        return View(await _citanje.DohvatiObjavljeneAsync(stranica, _poStranici));
    }

    // GET /Projekti/Detalji/5
    public async Task<IActionResult> Detalji(int id, int? ocjena)
    {
        var projekt = await _citanje.DohvatiJavniAsync(id);
        if (projekt is null) return NotFound();

        await _citanje.PovecajBrojPregledaAsync(id);   // TIM4-167
        projekt.BrojPregleda += 1;                     // da se povecanje odmah vidi

        // TIM4-187, TIM4-168: feedback na stranici projekta
        ViewData["Feedback"] = await _feedback.DohvatiZaProjektAsync(id, _korisnik.Id, ocjena);

        // TIM4-68: otvoreni oglasi i obrazac za slanje ponude za suradnju
        ViewData["Oglasi"] = await _ponude.ZaProjektAsync(id, _korisnik.Id);

        return View(projekt);
    }

    // GET /Projekti/Novi
    [HttpGet]
    public async Task<IActionResult> Novi()
    {
        if (!_korisnik.Id.HasValue)
            return RedirectToAction("Prijava", "Racun");

        return View(new NoviProjektViewModel { Kategorije = await KategorijeAsync() });
    }

    // POST /Projekti/Novi
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Novi(NoviProjektViewModel model)
    {
        if (_korisnik.Id is not int vlasnikId)
            return RedirectToAction("Prijava", "Racun");

        if (ModelState.IsValid)
        {
            var rezultat = await _pisanje.StvoriAsync(
                new NoviProjekt(model.Naziv, model.Opis, model.KategorijaId, model.Objavi),
                vlasnikId);

            if (rezultat.Uspjeh)
                return model.Objavi
                    ? RedirectToAction(nameof(Detalji), new { id = rezultat.ProjektId })
                    : RedirectToAction(nameof(MojiProjekti));

            ModelState.AddModelError(rezultat.Polje ?? "", rezultat.Greska ?? "Spremanje nije uspjelo.");
        }

        // greska: obrazac se vraca s unesenim podacima (kriterij prihvacanja)
        model.Kategorije = await KategorijeAsync();
        return View(model);
    }

    // GET /Projekti/Uredi/5  (TIM4-55, TIM4-62)
    [HttpGet]
    public async Task<IActionResult> Uredi(int id)
    {
        if (_korisnik.Id is not int vlasnikId)
            return RedirectToAction("Prijava", "Racun");

        var projekt = await _uredivanje.DohvatiZaUredivanjeAsync(id, vlasnikId);
        if (projekt is null) return NotFound();

        return View(new UrediProjektViewModel
        {
            Id = projekt.Id,
            Naziv = projekt.Naziv,
            Opis = projekt.Opis,
            KategorijaId = projekt.KategorijaId,
            JeObjavljen = projekt.JeObjavljen,
            DatumZadnjeIzmjene = projekt.DatumZadnjeIzmjene,
            Kategorije = await KategorijeAsync()
        });
    }

    // POST /Projekti/Uredi/5  (TIM4-55, TIM4-62)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Uredi(UrediProjektViewModel model)
    {
        if (_korisnik.Id is not int vlasnikId)
            return RedirectToAction("Prijava", "Racun");

        if (ModelState.IsValid)
        {
            // Builder: zahtjev se slaze korak po korak, provjera potpunosti je u Sagradi()
            var izmjena = IzmjenaProjekta.Za(model.Id, vlasnikId)
                                         .SNazivom(model.Naziv)
                                         .SOpisom(model.Opis)
                                         .UKategoriji(model.KategorijaId)
                                         .Sagradi();

            // Facade: jedan poziv pokriva pravila, spremanje i obavijesti
            var rezultat = await _uredivanje.PrimijeniAsync(izmjena);

            if (rezultat.Uspjeh)
            {
                TempData["Poruka"] = "Izmjene su spremljene.";
                return RedirectToAction(nameof(MojiProjekti));
            }

            // Greska vezana uz polje obrasca prikazuje se uz to polje; sve ostalo
            // (npr. projekt vise ne postoji) ide u sazetak iznad obrasca, inace bi se izgubilo.
            var polje = rezultat.Polje is nameof(model.Naziv) or nameof(model.Opis) or nameof(model.KategorijaId)
                ? rezultat.Polje
                : string.Empty;

            ModelState.AddModelError(polje, rezultat.Greska ?? "Spremanje nije uspjelo.");
        }

        model.Kategorije = await KategorijeAsync();
        return View(model);
    }

    // GET /Projekti/MojiProjekti
    public async Task<IActionResult> MojiProjekti()
    {
        if (_korisnik.Id is not int vlasnikId)
            return RedirectToAction("Prijava", "Racun");

        var moji = await _db.Projekti
            .AsNoTracking()
            .Where(p => p.VlasnikId == vlasnikId && !p.JeObrisan)
            .Include(p => p.Kategorija)
            .Include(p => p.Materijali)
            .OrderByDescending(p => p.DatumKreiranja)
            .ToListAsync();

        return View(moji);
    }

    // POST /Projekti/Status  (TIM4-63)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Status(int id, StatusProjekta status)
    {
        if (_korisnik.Id is not int vlasnikId)
            return RedirectToAction("Prijava", "Racun");

        // vrijednost koja uopce nije status ne smije se tiho pretvoriti u "U izradi"
        if (!ModelState.IsValid)
        {
            TempData["Greska"] = "Nepoznat status projekta.";
            return RedirectToAction(nameof(MojiProjekti));
        }

        var rezultat = await _upravljanje.PromijeniStatusAsync(id, vlasnikId, status);
        return NatragNaMoje(rezultat, "Status projekta je promijenjen.");
    }

    // POST /Projekti/Vidljivost  (TIM4-63)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Vidljivost(int id, bool objavljen)
    {
        if (_korisnik.Id is not int vlasnikId)
            return RedirectToAction("Prijava", "Racun");

        var rezultat = await _upravljanje.PostaviVidljivostAsync(id, vlasnikId, objavljen);
        return NatragNaMoje(rezultat, objavljen ? "Projekt je objavljen." : "Projekt je vraćen u skicu.");
    }

    // POST /Projekti/Obrisi  (TIM4-63)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Obrisi(int id)
    {
        if (_korisnik.Id is not int vlasnikId)
            return RedirectToAction("Prijava", "Racun");

        var rezultat = await _upravljanje.ObrisiAsync(id, vlasnikId);
        return NatragNaMoje(rezultat, "Projekt je obrisan i više nije vidljiv drugima.");
    }

    private IActionResult NatragNaMoje(RezultatProjekta rezultat, string porukaUspjeha)
    {
        if (rezultat.Uspjeh) TempData["Poruka"] = porukaUspjeha;
        else                 TempData["Greska"] = rezultat.Greska;

        return RedirectToAction(nameof(MojiProjekti));
    }

    private async Task<IEnumerable<SelectListItem>> KategorijeAsync() =>
        await _db.Kategorije
            .AsNoTracking()
            .OrderBy(k => k.Naziv)
            .Select(k => new SelectListItem { Value = k.Id.ToString(), Text = k.Naziv })
            .ToListAsync();
}
