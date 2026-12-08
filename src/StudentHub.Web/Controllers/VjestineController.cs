using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentHub.Web.Services;
using StudentHub.Web.Services.Vjestine;
using StudentHub.Web.ViewModels;

namespace StudentHub.Web.Controllers;

/// <summary>
/// Odabir podrucja strucnosti i vjestina na profilu (TIM4-59).
/// Ovisi o tri uska sucelja (popis, citanje, uredivanje), ne o bazi (DIP, ISP).
/// </summary>
[Authorize]
public class VjestineController : Controller
{
    private readonly IKatalogVjestina _katalog;
    private readonly IVjestineKorisnikaCitanje _citanje;
    private readonly IVjestineKorisnikaUredivanje _uredivanje;
    private readonly ITrenutniKorisnik _korisnik;

    public VjestineController(
        IKatalogVjestina katalog,
        IVjestineKorisnikaCitanje citanje,
        IVjestineKorisnikaUredivanje uredivanje,
        ITrenutniKorisnik korisnik)
    {
        _katalog = katalog;
        _citanje = citanje;
        _uredivanje = uredivanje;
        _korisnik = korisnik;
    }

    // GET /Vjestine
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (_korisnik.Id is not int id) return Challenge();

        return View(await SloziAsync(id));
    }

    // POST /Vjestine/Spremi
    // Neoznacene kvacice se uopce ne salju, pa "nista oznaceno" stize kao null i znaci "ukloni sve".
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Spremi(int[]? odabrane)
    {
        if (_korisnik.Id is not int id) return Challenge();

        var rezultat = await _uredivanje.SpremiAsync(id, odabrane ?? []);

        if (rezultat.Uspjeh)
            TempData["Poruka"] = "Vještine su spremljene.";
        else
            TempData["Greska"] = rezultat.Greska;

        return RedirectToAction(nameof(Index));
    }

    private async Task<VjestineViewModel> SloziAsync(int korisnikId)
    {
        var sve = await _katalog.SveAsync();
        var moje = await _citanje.DohvatiAsync(korisnikId);
        var mojeIds = moje.Odabrane.Select(v => v.Id).ToHashSet();

        return new VjestineViewModel
        {
            Stavke = sve.Select(v => new VjestinaOdabir(v.Id, v.Naziv, mojeIds.Contains(v.Id))).ToList(),
            UlaziUPreporuke = moje.UlaziUPreporuke
        };
    }
}
