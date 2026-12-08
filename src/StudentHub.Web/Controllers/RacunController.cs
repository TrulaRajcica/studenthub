using Microsoft.AspNetCore.Mvc;
using StudentHub.Web.Services.Racun;
using StudentHub.Web.ViewModels;

namespace StudentHub.Web.Controllers;

/// <summary>
/// Korisnicki racun: registracija, prijava i odjava. Kontroler samo prevodi HTTP zahtjev u pozive servisa
/// i rezultat u odgovor; baza, hashiranje i claimovi su iza sucelja (SRP, DIP). Ranije je ovdje bila sva
/// ta logika zajedno, pa se kontroler mijenjao zbog svake od njih. Obnova lozinke je u LozinkaController.
/// </summary>
public class RacunController : Controller
{
    private readonly IRegistracija _registracija;
    private readonly IAutentifikacija _autentifikacija;
    private readonly ISesijaKorisnika _sesija;

    public RacunController(IRegistracija registracija, IAutentifikacija autentifikacija, ISesijaKorisnika sesija)
    {
        _registracija = registracija;
        _autentifikacija = autentifikacija;
        _sesija = sesija;
    }

    // GET /Racun/Registracija
    [HttpGet]
    public IActionResult Registracija() => View(new RegistracijaViewModel());

    // POST /Racun/Registracija
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registracija(RegistracijaViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);   // ime, prezime i e-mail ostaju u obrascu; lozinka se iz sigurnosnih razloga ne vraca

        var rezultat = await _registracija.RegistrirajAsync(
            new PodaciRegistracije(model.Ime, model.Prezime, model.Email, model.Lozinka));

        if (!rezultat.Uspjeh)
        {
            // Polje je naziv svojstva u obrascu (npr. "Email"), pa se poruka prikazuje uz pravo polje.
            ModelState.AddModelError(rezultat.Polje ?? string.Empty, rezultat.Greska!);
            return View(model);
        }

        // Post-Redirect-Get: osvjezavanje stranice ne salje obrazac ponovno
        return RedirectToAction(nameof(RegistracijaUspjesna));
    }

    // GET /Racun/Prijava
    [HttpGet]
    public IActionResult Prijava(string? returnUrl = null)
    {
        // vec prijavljenom korisniku obrazac ne treba
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Projekti");

        return View(new PrijavaViewModel { ReturnUrl = returnUrl });
    }

    // POST /Racun/Prijava
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Prijava(PrijavaViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var korisnik = await _autentifikacija.ProvjeriAsync(model.Email, model.Lozinka);

        // Ista poruka za nepostojeci e-mail i krivu lozinku, da napadac ne moze pogadati koji e-mailovi postoje.
        if (korisnik is null)
        {
            ModelState.AddModelError(string.Empty, "Neispravan e-mail ili lozinka.");
            return View(model);
        }

        await _sesija.PrijaviAsync(korisnik);

        // returnUrl smije biti samo adresa unutar ove aplikacije (zastita od preusmjeravanja na tuđu stranicu)
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);

        return RedirectToAction("Index", "Projekti");
    }

    // POST /Racun/Odjava
    // Samo POST: da je GET, bilo koja tuda stranica mogla bi te odjaviti običnom slikom ili linkom.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Odjava()
    {
        await _sesija.OdjaviAsync();
        return RedirectToAction("Index", "Home");
    }

    // GET /Racun/RegistracijaUspjesna
    [HttpGet]
    public IActionResult RegistracijaUspjesna() => View();
}
