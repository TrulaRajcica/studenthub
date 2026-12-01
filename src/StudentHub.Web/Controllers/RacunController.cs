using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.Services;
using StudentHub.Web.ViewModels;

namespace StudentHub.Web.Controllers;

/// <summary>Korisnicki racun: registracija, prijava i odjava.</summary>
public class RacunController : Controller
{
    // Hash lozinke koja ne pripada nikome. Koristi se kad e-mail ne postoji u bazi, da provjera lozinke
    // traje jednako dugo kao i za postojeci e-mail (bcrypt je namjerno spor). Bez ovoga bi se po vremenu
    // odgovora moglo saznati koji su e-mailovi registrirani.
    private static readonly string LazniHash = Lozinka.Hash("lozinka-koja-ne-pripada-nikome");

    private readonly StudentHubDbContext _db;

    public RacunController(StudentHubDbContext db) => _db = db;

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

        // SQLite usporeduje tekst osjetljivo na velika/mala slova, pa e-mail uvijek spremamo malim slovima.
        // Prijava (sljedeci PR) mora raditi istu normalizaciju.
        var email = model.Email.Trim().ToLowerInvariant();

        if (await _db.Korisnici.AnyAsync(k => k.Email == email))
        {
            ModelState.AddModelError(nameof(model.Email), "Račun s ovom e-mail adresom već postoji.");
            return View(model);
        }

        _db.Korisnici.Add(new Korisnik
        {
            Ime = model.Ime.Trim(),
            Prezime = model.Prezime.Trim(),
            Email = email,
            LozinkaHash = Lozinka.Hash(model.Lozinka),
            Uloga = UlogaKorisnika.Student   // uloga se nikad ne uzima iz obrasca
        });

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Dva istovremena zahtjeva s istim e-mailom: provjera iznad ih oba propusti,
            // a jedinstveni indeks u bazi odbije drugi.
            ModelState.AddModelError(nameof(model.Email), "Račun s ovom e-mail adresom već postoji.");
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

        // isti oblik e-maila kao pri registraciji (trim + mala slova)
        var email = model.Email.Trim().ToLowerInvariant();
        var korisnik = await _db.Korisnici.FirstOrDefaultAsync(k => k.Email == email);

        // Lozinku provjeravamo uvijek, cak i kad korisnik ne postoji (vidi LazniHash).
        var lozinkaTocna = Lozinka.Provjeri(model.Lozinka, korisnik?.LozinkaHash ?? LazniHash);

        // Ista poruka za nepostojeci e-mail i krivu lozinku, da napadac ne moze pogadati koji e-mailovi postoje.
        if (korisnik is null || !lozinkaTocna)
        {
            ModelState.AddModelError(string.Empty, "Neispravan e-mail ili lozinka.");
            return View(model);
        }

        // Ovdje ide provjera blokiranog korisnika (kriterij TIM4-137) kad Korisnik dobije polje za blokadu.

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, korisnik.Id.ToString()),
            new(ClaimTypes.Name, korisnik.PunoIme),
            new(ClaimTypes.Email, korisnik.Email),
            new(ClaimTypes.Role, korisnik.Uloga.ToString())
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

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
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    // GET /Racun/RegistracijaUspjesna
    [HttpGet]
    public IActionResult RegistracijaUspjesna() => View();
}
