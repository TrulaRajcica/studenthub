using Microsoft.AspNetCore.Mvc;
using StudentHub.Web.Services;
using StudentHub.Web.Services.Suradnja.Ponude;
using StudentHub.Web.ViewModels;

namespace StudentHub.Web.Controllers;

/// <summary>
/// Slanje i povlacenje ponude za suradnju (TIM4-68).
///
/// Kontroler zna samo dvije stvari: koga pita (SlanjePonude, PovlacenjePonude) i kamo vraca
/// korisnika. Redoslijed koraka, pravila i obavijest vlasniku su u servisnom sloju.
/// </summary>
[Route("Ponude")]
public class PonudeController : Controller
{
    private readonly SlanjePonude _slanje;
    private readonly PovlacenjePonude _povlacenje;
    private readonly IPonudeCitanje _citanje;
    private readonly ITrenutniKorisnik _korisnik;

    public PonudeController(SlanjePonude slanje, PovlacenjePonude povlacenje,
                            IPonudeCitanje citanje, ITrenutniKorisnik korisnik)
    {
        _slanje = slanje;
        _povlacenje = povlacenje;
        _citanje = citanje;
        _korisnik = korisnik;
    }

    // POST /Ponude/Posalji
    [HttpPost("Posalji")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Posalji(NovaPonudaViewModel model)
    {
        if (_korisnik.Id is not int kandidatId)
            return RedirectToAction("Prijava", "Racun");

        if (model.OglasId <= 0) return NotFound();

        if (!ModelState.IsValid)
            return NatragSGreskom(model, PrvaGreska() ?? "Provjeri unos.");

        var rezultat = await _slanje.PosaljiAsync(model.OglasId, kandidatId, model.Poruka);

        if (!rezultat.Uspjeh)
            return NatragSGreskom(model, rezultat.Greska ?? "Slanje ponude nije uspjelo.");

        TempData["Poruka"] = "Ponuda je poslana. Vlasnik projekta je obaviješten.";
        return RedirectToAction("Detalji", "Projekti", new { id = model.ProjektId });
    }

    // POST /Ponude/5/Povuci
    [HttpPost("{ponudaId:int}/Povuci")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Povuci(int ponudaId)
    {
        if (_korisnik.Id is not int kandidatId)
            return RedirectToAction("Prijava", "Racun");

        var rezultat = await _povlacenje.PovuciAsync(ponudaId, kandidatId);

        if (rezultat.Uspjeh)
            TempData["Poruka"] = "Ponuda je povučena. Vlasnik projekta je obaviješten.";
        else
            TempData["Greska"] = rezultat.Greska;

        return RedirectToAction(nameof(Moje));
    }

    // GET /Ponude/Moje
    [HttpGet("Moje")]
    public async Task<IActionResult> Moje()
    {
        if (_korisnik.Id is not int kandidatId)
            return RedirectToAction("Prijava", "Racun");

        return View(await _citanje.MojePonudeAsync(kandidatId));
    }

    /// <summary>
    /// Vraca korisnika na stranicu projekta s porukom o gresci, ali i s tekstom koji je napisao:
    /// popratna poruka zna biti dugacka i ne smije nestati zbog odbijene provjere.
    /// </summary>
    private IActionResult NatragSGreskom(NovaPonudaViewModel model, string greska)
    {
        TempData["Greska"] = greska;
        TempData["PonudaOglasId"] = model.OglasId;
        TempData["PonudaPoruka"] = model.Poruka;

        return RedirectToAction("Detalji", "Projekti", new { id = model.ProjektId });
    }

    private string? PrvaGreska() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault();
}
