using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using StudentHub.Web.Services.Racun;
using StudentHub.Web.ViewModels;

namespace StudentHub.Web.Controllers;

/// <summary>
/// Obnova zaboravljene lozinke (TIM4-188): zahtjev za poveznicu i postavljanje nove lozinke.
/// Zaseban kontroler jer obnova ima drukciji razlog za promjenu od prijave i registracije (SRP);
/// ovisi o dva uska sucelja, ne o bazi ni o slanju e-maila (ISP, DIP).
/// </summary>
public class LozinkaController : Controller
{
    private readonly IZahtjevZaObnovu _zahtjev;
    private readonly IPostavljanjeNoveLozinke _nova;
    private readonly ObnovaLozinkeOpcije _opcije;

    public LozinkaController(IZahtjevZaObnovu zahtjev, IPostavljanjeNoveLozinke nova, IOptions<ObnovaLozinkeOpcije> opcije)
    {
        _zahtjev = zahtjev;
        _nova = nova;
        _opcije = opcije.Value;
    }

    // GET /Lozinka/Zaboravljena
    [HttpGet]
    public IActionResult Zaboravljena() => View(new ZaboravljenaLozinkaViewModel());

    // POST /Lozinka/Zaboravljena
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Zaboravljena(ZaboravljenaLozinkaViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var rezultat = await _zahtjev.ZatraziAsync(model.Email, IzradiPoveznicu);

        if (!rezultat.Uspjeh)
        {
            ModelState.AddModelError(string.Empty, rezultat.Greska!);
            return View(model);
        }

        // Isti odgovor bez obzira postoji li racun s tim e-mailom (ne otkrivamo registrirane adrese).
        return RedirectToAction(nameof(ZahtjevPoslan));
    }

    // GET /Lozinka/ZahtjevPoslan
    [HttpGet]
    public IActionResult ZahtjevPoslan() => View();

    // GET /Lozinka/Nova?token=...
    [HttpGet]
    public async Task<IActionResult> Nova(string? token)
    {
        if (!await _nova.JeValjanaAsync(token))
            return View("NevaljanaPoveznica");

        return View(new NovaLozinkaViewModel { Token = token! });
    }

    // POST /Lozinka/Nova
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Nova(NovaLozinkaViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var rezultat = await _nova.PostaviAsync(model.Token, model.Lozinka);

        if (rezultat.Uspjeh)
        {
            TempData["Poruka"] = "Lozinka je promijenjena. Prijavi se novom lozinkom.";
            return RedirectToAction("Prijava", "Racun");
        }

        // Greska bez polja znaci da poveznica vise ne vrijedi; greska s poljem je problem u unesenoj lozinki.
        if (rezultat.Polje is null)
            return View("NevaljanaPoveznica");

        ModelState.AddModelError(rezultat.Polje, rezultat.Greska!);
        return View(model);
    }

    /// <summary>Potpuna poveznica za e-mail. Kontroler je gradi jer samo on zna rute.</summary>
    private string IzradiPoveznicu(string token)
    {
        var putanja = Url.Action(nameof(Nova), "Lozinka", new { token })!;

        // Zadan javni URL ima prednost pred Host zaglavljem zahtjeva (vidi ObnovaLozinkeOpcije.JavniUrl).
        return string.IsNullOrWhiteSpace(_opcije.JavniUrl)
            ? $"{Request.Scheme}://{Request.Host}{putanja}"
            : _opcije.JavniUrl.TrimEnd('/') + putanja;
    }
}
