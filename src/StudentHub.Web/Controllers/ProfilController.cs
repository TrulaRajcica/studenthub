using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentHub.Web.Services;
using StudentHub.Web.Services.Profil;
using StudentHub.Web.Services.Racun;
using StudentHub.Web.Services.Vjestine;
using StudentHub.Web.ViewModels;

namespace StudentHub.Web.Controllers;

/// <summary>
/// Profil prijavljenog korisnika: prikaz, uredivanje podataka i profilna slika (TIM4-6).
/// Kontroler ovisi samo o uskim suceljima, ne o bazi ni o datotecnom sustavu (DIP, ISP),
/// a ne radi nista osim prevodenja HTTP zahtjeva u pozive servisa (SRP).
/// </summary>
[Authorize]
public class ProfilController : Controller
{
    /// <summary>Izrezana slika je mala (256x256); ovo je samo gornja granica zahtjeva.</summary>
    private const long GranicaZahtjevaSlike = 6L * 1024 * 1024;

    private readonly IProfilCitanje _citanje;
    private readonly IUredivanjeProfila _uredivanje;
    private readonly IProfilnaSlika _slika;
    private readonly IVjestineKorisnikaCitanje _vjestine;
    private readonly ITrenutniKorisnik _korisnik;
    private readonly ISesijaKorisnika _sesija;

    public ProfilController(
        IProfilCitanje citanje,
        IUredivanjeProfila uredivanje,
        IProfilnaSlika slika,
        IVjestineKorisnikaCitanje vjestine,
        ITrenutniKorisnik korisnik,
        ISesijaKorisnika sesija)
    {
        _citanje = citanje;
        _uredivanje = uredivanje;
        _slika = slika;
        _vjestine = vjestine;
        _korisnik = korisnik;
        _sesija = sesija;
    }

    // GET /Profil
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (_korisnik.Id is not int id) return Challenge();

        var profil = await _citanje.DohvatiAsync(id);
        if (profil is null) return NotFound();

        return View(new ProfilPrikazViewModel(profil, await _vjestine.DohvatiAsync(id)));
    }

    // GET /Profil/Uredi
    [HttpGet]
    public async Task<IActionResult> Uredi()
    {
        if (_korisnik.Id is not int id) return Challenge();

        var profil = await _citanje.DohvatiAsync(id);
        if (profil is null) return NotFound();

        return View(new UrediProfilViewModel
        {
            Ime = profil.Ime,
            Prezime = profil.Prezime,
            Biografija = profil.Biografija,
            Email = profil.Email,
            ProfilnaSlikaUrl = profil.ProfilnaSlikaUrl
        });
    }

    // POST /Profil/Uredi
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Uredi(UrediProfilViewModel model)
    {
        if (_korisnik.Id is not int id) return Challenge();

        if (!ModelState.IsValid)
            return await VratiObrazacAsync(id, model);

        var rezultat = await _uredivanje.SpremiAsync(id, new IzmjenaProfila(model.Ime, model.Prezime, model.Biografija));
        if (!rezultat.Uspjeh)
        {
            ModelState.AddModelError(string.Empty, rezultat.Greska!);
            return await VratiObrazacAsync(id, model);
        }

        // Ime je upisano u prijavni cookie, pa ga osvjezavamo: promjena je odmah vidljiva i u izborniku.
        var korisnik = await _korisnik.DohvatiAsync();
        if (korisnik is not null)
            await _sesija.PrijaviAsync(korisnik);

        TempData["Poruka"] = "Podaci profila su spremljeni.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Profil/Slika
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(GranicaZahtjevaSlike)]
    public async Task<IActionResult> Slika(IFormFile? slika)
    {
        if (_korisnik.Id is not int id) return Challenge();

        if (slika is null || slika.Length == 0)
        {
            TempData["Greska"] = "Odaberi sliku prije slanja.";
            return RedirectToAction(nameof(Uredi));
        }

        await using var tok = slika.OpenReadStream();
        var rezultat = await _slika.PostaviAsync(id, tok, slika.FileName);

        if (rezultat.Uspjeh)
            TempData["Poruka"] = "Profilna slika je spremljena.";
        else
            TempData["Greska"] = rezultat.Greska;

        return RedirectToAction(nameof(Uredi));
    }

    // POST /Profil/UkloniSliku
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UkloniSliku()
    {
        if (_korisnik.Id is not int id) return Challenge();

        var rezultat = await _slika.UkloniAsync(id);

        if (rezultat.Uspjeh)
            TempData["Poruka"] = "Profilna slika je uklonjena.";
        else
            TempData["Greska"] = rezultat.Greska;

        return RedirectToAction(nameof(Uredi));
    }

    /// <summary>Email i slika se ne salju obrascem, pa ih pri ponovnom prikazu vracamo iz baze.</summary>
    private async Task<IActionResult> VratiObrazacAsync(int korisnikId, UrediProfilViewModel model)
    {
        var profil = await _citanje.DohvatiAsync(korisnikId);
        model.Email = profil?.Email ?? "";
        model.ProfilnaSlikaUrl = profil?.ProfilnaSlikaUrl;
        return View(model);
    }
}
