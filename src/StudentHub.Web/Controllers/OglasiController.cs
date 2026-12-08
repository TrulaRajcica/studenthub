using Microsoft.AspNetCore.Mvc;
using StudentHub.Web.Services;
using StudentHub.Web.Services.Oglasi;
using StudentHub.Web.Services.Vjestine;
using StudentHub.Web.ViewModels;

namespace StudentHub.Web.Controllers;

/// <summary>
/// Oglasi za suradnike na projektu (TIM4-52).
///
/// Kontroler ovisi samo o suceljima IOglasiCitanje, IOglasiPisanje i IKatalogVjestina (DIP).
/// Ne zna koja poslovna pravila vrijede ni kako se oglas sprema.
/// </summary>
public class OglasiController : Controller
{
    private readonly IOglasiCitanje _citanje;
    private readonly IOglasiPisanje _pisanje;
    private readonly IKatalogVjestina _vjestine;
    private readonly ITrenutniKorisnik _korisnik;

    public OglasiController(IOglasiCitanje citanje, IOglasiPisanje pisanje,
                            IKatalogVjestina vjestine, ITrenutniKorisnik korisnik)
    {
        _citanje = citanje;
        _pisanje = pisanje;
        _vjestine = vjestine;
        _korisnik = korisnik;
    }

    // GET /Oglasi/Projekt/5 - oglasi jednog projekta, za vlasnika
    public async Task<IActionResult> Projekt(int projektId)
    {
        if (_korisnik.Id is not int vlasnikId)
            return RedirectToAction("Prijava", "Racun");

        var projekt = await _citanje.MojProjektAsync(projektId, vlasnikId);
        if (projekt is null) return NotFound();

        ViewData["Projekt"] = projekt;
        return View(await _citanje.ZaProjektAsync(projektId));
    }

    // GET /Oglasi/Novi?projektId=5
    [HttpGet]
    public async Task<IActionResult> Novi(int projektId)
    {
        if (_korisnik.Id is not int vlasnikId)
            return RedirectToAction("Prijava", "Racun");

        var projekt = await _citanje.MojProjektAsync(projektId, vlasnikId);
        if (projekt is null) return NotFound();

        return View(new NoviOglasViewModel
        {
            ProjektId = projekt.Id,
            ProjektNaziv = projekt.Naziv,
            SveVjestine = await _vjestine.SveAsync()
        });
    }

    // POST /Oglasi/Novi
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Novi(NoviOglasViewModel model)
    {
        if (_korisnik.Id is not int vlasnikId)
            return RedirectToAction("Prijava", "Racun");

        if (ModelState.IsValid)
        {
            var rezultat = await _pisanje.ObjaviAsync(
                new NoviOglas(model.ProjektId, model.NazivUloge, model.Opis, model.BrojMjesta, model.VjestinaIds),
                vlasnikId);

            if (rezultat.Uspjeh)
            {
                TempData["Poruka"] = "Oglas je objavljen.";
                return RedirectToAction(nameof(Projekt), new { projektId = model.ProjektId });
            }

            ModelState.AddModelError(rezultat.Polje ?? string.Empty, rezultat.Greska!);
        }

        // Obrazac se vraca s unesenim podacima; lista vjestina se puni ponovno jer ne dolazi s klijenta.
        model.SveVjestine = await _vjestine.SveAsync();
        return View(model);
    }
}
