using Microsoft.AspNetCore.Mvc;
using StudentHub.Web.Services;
using StudentHub.Web.Services.Profil.Privatnost;
using StudentHub.Web.ViewModels;

namespace StudentHub.Web.Controllers;

/// <summary>
/// Tudi profili i pretraga korisnika (TIM4-153). Nema [Authorize]: vidljivost odlucuje postavka
/// svakog profila (posjetitelj koji nije prijavljen smije vidjeti samo ono sto je javno).
/// </summary>
public class KorisniciController : Controller
{
    private readonly IPregledProfila _pregled;
    private readonly IPretragaKorisnika _pretraga;
    private readonly ITrenutniKorisnik _korisnik;

    public KorisniciController(IPregledProfila pregled, IPretragaKorisnika pretraga, ITrenutniKorisnik korisnik)
    {
        _pregled = pregled;
        _pretraga = pretraga;
        _korisnik = korisnik;
    }

    // GET /Korisnici?upit=ana
    [HttpGet]
    public async Task<IActionResult> Index(string? upit)
    {
        var rezultati = await _pretraga.TraziAsync(upit, _korisnik.Id);
        return View(new PretragaKorisnikaViewModel(upit, rezultati));
    }

    // GET /Korisnici/Profil/5
    [HttpGet]
    public async Task<IActionResult> Profil(int id)
    {
        // Vlastiti profil ima svoju stranicu s uredivanjem.
        if (_korisnik.Id == id) return RedirectToAction("Index", "Profil");

        var rezultat = await _pregled.PregledajAsync(id, _korisnik.Id);

        return rezultat.Status switch
        {
            StatusPregleda.Ok => View(rezultat.Prikaz),
            StatusPregleda.ZahtijevaPrijavu => Challenge(),
            // Nedostupan profil izgleda isto kao nepostojeci, da se ne otkriva tko ima profil.
            _ => NotFound()
        };
    }
}
