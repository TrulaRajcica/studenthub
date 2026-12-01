using Microsoft.AspNetCore.Mvc;
using StudentHub.Web.Models.ViewModels;
using StudentHub.Web.Services;

namespace StudentHub.Web.Controllers;

/// <summary>
/// Feedback na projektima - TIM4-41 (unos) i TIM4-187 (prikaz).
///
/// Stranica /Feedback/Projekt/5 postoji da se tok moze pokazati dok stranica
/// detalja projekta (TIM4-166) nije gotova. Kad bude, u nju se ubacuju partiali
/// _OcjenaProjekta i _FeedbackSekcija, a ova stranica se moze maknuti.
/// </summary>
public class FeedbackController : Controller
{
    private readonly FeedbackServis _servis;
    private readonly ITrenutniKorisnik _korisnik;

    public FeedbackController(FeedbackServis servis, ITrenutniKorisnik korisnik)
    {
        _servis = servis;
        _korisnik = korisnik;
    }

    // GET /Feedback/Projekt/5?ocjena=4
    public async Task<IActionResult> Projekt(int id, int? ocjena)
    {
        // Stranica projekta je sada /Projekti/Detalji/{id} (TIM4-187).
        // Ova ruta ostaje da stare poveznice ne puknu.
        return RedirectToActionPermanent("Detalji", "Projekti", new { id, ocjena });

#pragma warning disable CS0162
        var vm = await _servis.DohvatiZaProjektAsync(id, _korisnik.Id, ocjena);
        if (vm is null) return NotFound();

        return View(vm);
#pragma warning restore CS0162
    }

    // POST /Feedback/Objavi
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Objavi(UnosFeedbackaVm unos)
    {
        if (_korisnik.Id is not int autorId)
            return RedirectToAction("Detalji", "Projekti", new { id = unos.ProjektId });

        if (ModelState.IsValid)
        {
            var rezultat = await _servis.ObjaviAsync(unos.ProjektId, autorId, unos.Komentar, unos.Ocjena);

            if (rezultat.Uspjeh)
            {
                TempData["Poruka"] = "Komentar je objavljen.";
                return RedirectToAction("Detalji", "Projekti", new { id = unos.ProjektId });
            }

            ModelState.AddModelError(string.Empty, rezultat.Greska!);
        }

        // Obrazac se vraca s unesenim tekstom da korisnik ne pise ponovno.
        var vm = await _servis.DohvatiZaProjektAsync(unos.ProjektId, autorId, null);
        if (vm is null) return NotFound();

        vm.Obrazac = unos;
        return View(nameof(Projekt), vm);
    }
}
