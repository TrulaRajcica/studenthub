using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentHub.Web.Services;
using StudentHub.Web.Services.Profil.Privatnost;
using StudentHub.Web.ViewModels;

namespace StudentHub.Web.Controllers;

/// <summary>Postavke privatnosti vlastitog profila (TIM4-152, TIM4-154).</summary>
[Authorize]
public class PrivatnostController : Controller
{
    private readonly IPostavkePrivatnosti _postavke;
    private readonly IKatalogRazinaVidljivosti _katalog;
    private readonly ITrenutniKorisnik _korisnik;

    public PrivatnostController(IPostavkePrivatnosti postavke, IKatalogRazinaVidljivosti katalog, ITrenutniKorisnik korisnik)
    {
        _postavke = postavke;
        _katalog = katalog;
        _korisnik = korisnik;
    }

    // GET /Privatnost
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (_korisnik.Id is not int id) return Challenge();

        var postavke = await _postavke.DohvatiAsync(id);
        if (postavke is null) return NotFound();

        return View(PrivatnostViewModel.Iz(postavke, _katalog.Razine));
    }

    // POST /Privatnost
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(PrivatnostViewModel model)
    {
        if (_korisnik.Id is not int id) return Challenge();

        var rezultat = await _postavke.SpremiAsync(id, model.UPostavke());
        if (!rezultat.Uspjeh)
        {
            ModelState.AddModelError(string.Empty, rezultat.Greska!);
            model.Razine = _katalog.Razine;
            return View(model);
        }

        TempData["Poruka"] = "Postavke privatnosti su spremljene.";
        return RedirectToAction(nameof(Index));
    }
}
