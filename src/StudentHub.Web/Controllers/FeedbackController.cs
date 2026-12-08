using Microsoft.AspNetCore.Mvc;
using StudentHub.Web.Models.ViewModels;
using StudentHub.Web.Services;
using StudentHub.Web.Services.Feedback;

namespace StudentHub.Web.Controllers;

/// <summary>
/// Feedback na projektima: objava (TIM4-41) te uredivanje i brisanje vlastitog
/// komentara (TIM4-144). Prikaz je na stranici projekta (TIM4-187).
///
/// Kontroler ovisi samo o suceljima IFeedbackCitanje i IFeedbackPisanje (DIP) i ne zna
/// ni koja pravila vrijede ni kako se racuna prosjecna ocjena.
/// </summary>
public class FeedbackController : Controller
{
    private readonly IFeedbackCitanje _citanje;
    private readonly IFeedbackPisanje _pisanje;
    private readonly IOdgovoriPisanje _odgovori;
    private readonly ITrenutniKorisnik _korisnik;

    public FeedbackController(IFeedbackCitanje citanje, IFeedbackPisanje pisanje,
                              IOdgovoriPisanje odgovori, ITrenutniKorisnik korisnik)
    {
        _citanje = citanje;
        _pisanje = pisanje;
        _odgovori = odgovori;
        _korisnik = korisnik;
    }

    // GET /Feedback/Projekt/5 - stara ruta, ostaje da postojece poveznice ne puknu
    public IActionResult Projekt(int id, int? ocjena) =>
        RedirectToAction("Detalji", "Projekti", new { id, ocjena });

    // POST /Feedback/Objavi
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Objavi(UnosFeedbackaVm unos)
    {
        if (_korisnik.Id is not int autorId)
            return RedirectToAction("Prijava", "Racun");

        if (!ModelState.IsValid)
            return NaDetalje(unos.ProjektId, PrvaGreska());

        var rezultat = await _pisanje.ObjaviAsync(
            new NoviFeedback(unos.ProjektId, unos.Komentar, unos.Ocjena), autorId);

        return NaDetalje(unos.ProjektId, rezultat.Uspjeh ? null : rezultat.Greska,
                         rezultat.Uspjeh ? "Komentar je objavljen." : null);
    }

    // GET /Feedback/Uredi/12
    [HttpGet]
    public async Task<IActionResult> Uredi(int id)
    {
        if (_korisnik.Id is not int autorId)
            return RedirectToAction("Prijava", "Racun");

        var feedback = await _citanje.DohvatiVlastitiAsync(id, autorId);
        if (feedback is null) return NotFound();

        return View(new IzmjenaFeedbackaVm
        {
            FeedbackId = feedback.Id,
            ProjektId = feedback.ProjektId,
            ProjektNaziv = feedback.Projekt?.Naziv ?? "",
            Komentar = feedback.Komentar,
            Ocjena = feedback.Ocjena
        });
    }

    // POST /Feedback/Uredi
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Uredi(IzmjenaFeedbackaVm izmjena)
    {
        if (_korisnik.Id is not int autorId)
            return RedirectToAction("Prijava", "Racun");

        if (ModelState.IsValid)
        {
            var rezultat = await _pisanje.IzmijeniAsync(
                izmjena.FeedbackId, autorId, izmjena.Komentar, izmjena.Ocjena);

            if (rezultat.Uspjeh)
                return NaDetalje(izmjena.ProjektId, null, "Komentar je izmijenjen.");

            ModelState.AddModelError(string.Empty, rezultat.Greska!);
        }

        return View(izmjena);
    }

    // POST /Feedback/Obrisi/12
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Obrisi(int id, int projektId)
    {
        if (_korisnik.Id is not int autorId)
            return RedirectToAction("Prijava", "Racun");

        var rezultat = await _pisanje.ObrisiAsync(id, autorId);

        return NaDetalje(projektId, rezultat.Uspjeh ? null : rezultat.Greska,
                         rezultat.Uspjeh ? "Komentar je obrisan." : null);
    }

    // POST /Feedback/Odgovori - TIM4-46
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Odgovori(OdgovorVm odgovor)
    {
        if (_korisnik.Id is not int autorId)
            return RedirectToAction("Prijava", "Racun");

        if (!ModelState.IsValid)
            return NaDetalje(odgovor.ProjektId, PrvaGreska());

        var rezultat = await _odgovori.ObjaviAsync(new NoviOdgovor(odgovor.FeedbackId, odgovor.Tekst), autorId);

        return NaDetalje(odgovor.ProjektId, rezultat.Uspjeh ? null : rezultat.Greska,
                         rezultat.Uspjeh ? "Odgovor je objavljen." : null);
    }

    // POST /Feedback/ObrisiOdgovor - TIM4-46
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ObrisiOdgovor(int id, int projektId)
    {
        if (_korisnik.Id is not int autorId)
            return RedirectToAction("Prijava", "Racun");

        var rezultat = await _odgovori.ObrisiAsync(id, autorId);

        return NaDetalje(projektId, rezultat.Uspjeh ? null : rezultat.Greska,
                         rezultat.Uspjeh ? "Odgovor je obrisan." : null);
    }

    private string? PrvaGreska() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault();

    private IActionResult NaDetalje(int projektId, string? greska, string? poruka = null)
    {
        if (greska is not null) TempData["Greska"] = greska;
        if (poruka is not null) TempData["Poruka"] = poruka;
        return RedirectToAction("Detalji", "Projekti", new { id = projektId });
    }
}
