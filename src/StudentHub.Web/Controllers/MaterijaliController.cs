using Microsoft.AspNetCore.Mvc;
using StudentHub.Web.Services;
using StudentHub.Web.Services.Projekti.Materijali;

namespace StudentHub.Web.Controllers;

/// <summary>
/// Demonstracijski materijali projekta (TIM4-61).
/// Vlastiti kontroler, jer projekti i materijali imaju razlicite razloge za promjenu (SRP).
/// </summary>
[Route("Materijali")]
public class MaterijaliController : Controller
{
    private readonly IMaterijaliProjekta _materijali;
    private readonly ITrenutniKorisnik _korisnik;

    /// <summary>50 MB iz kriterija prihvacanja + rezerva za ostatak obrasca.
    /// Vece zahtjeve odbija middleware u Program.cs, po Content-Length zaglavlju.</summary>
    private const long GranicaZahtjeva = NajvisePedesetMb.Granica + 2 * 1024 * 1024;

    public MaterijaliController(IMaterijaliProjekta materijali, ITrenutniKorisnik korisnik)
    {
        _materijali = materijali;
        _korisnik = korisnik;
    }

    // GET /Materijali/Projekt/5
    [HttpGet("Projekt/{projektId:int}")]
    public async Task<IActionResult> Projekt(int projektId)
    {
        if (_korisnik.Id is not int vlasnikId)
            return RedirectToAction("Prijava", "Racun");

        var projekt = await _materijali.DohvatiZaVlasnikaAsync(projektId, vlasnikId);
        if (projekt is null) return NotFound();

        return View(projekt);
    }

    // POST /Materijali/Projekt/5/Datoteka
    [HttpPost("Projekt/{projektId:int}/Datoteka")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(GranicaZahtjeva)]
    [RequestFormLimits(MultipartBodyLengthLimit = GranicaZahtjeva)]
    public async Task<IActionResult> DodajDatoteku(int projektId, IFormFile? datoteka)
    {
        if (_korisnik.Id is not int vlasnikId)
            return RedirectToAction("Prijava", "Racun");

        if (datoteka is null || datoteka.Length == 0)
            return NatragSGreskom(projektId, "Odaberi datoteku prije slanja.");

        await using var tok = datoteka.OpenReadStream();
        var rezultat = await _materijali.DodajDatotekuAsync(
            projektId, vlasnikId, tok, datoteka.FileName, datoteka.Length);

        return rezultat.Uspjeh
            ? NatragSPorukom(projektId, $"Dodano: {datoteka.FileName}")
            : NatragSGreskom(projektId, rezultat.Greska!);
    }

    // POST /Materijali/Projekt/5/Poveznica
    [HttpPost("Projekt/{projektId:int}/Poveznica")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DodajPoveznicu(int projektId, string poveznica, string? opis)
    {
        if (_korisnik.Id is not int vlasnikId)
            return RedirectToAction("Prijava", "Racun");

        var rezultat = await _materijali.DodajPoveznicuAsync(projektId, vlasnikId, poveznica ?? "", opis);

        return rezultat.Uspjeh
            ? NatragSPorukom(projektId, "Poveznica je dodana.")
            : NatragSGreskom(projektId, rezultat.Greska!);
    }

    // POST /Materijali/5/Zamijeni  (TIM4-55, TIM4-75)
    [HttpPost("{materijalId:int}/Zamijeni")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(GranicaZahtjeva)]
    [RequestFormLimits(MultipartBodyLengthLimit = GranicaZahtjeva)]
    public async Task<IActionResult> Zamijeni(int materijalId, int projektId, IFormFile? datoteka)
    {
        if (_korisnik.Id is not int vlasnikId)
            return RedirectToAction("Prijava", "Racun");

        if (datoteka is null || datoteka.Length == 0)
            return NatragSGreskom(projektId, "Odaberi novu datoteku prije zamjene.");

        await using var tok = datoteka.OpenReadStream();
        var rezultat = await _materijali.ZamijeniDatotekuAsync(
            materijalId, vlasnikId, tok, datoteka.FileName, datoteka.Length);

        return rezultat.Uspjeh
            ? NatragSPorukom(projektId, $"Zamijenjeno: {datoteka.FileName}")
            : NatragSGreskom(projektId, rezultat.Greska!);
    }

    // POST /Materijali/5/Obrisi
    [HttpPost("{materijalId:int}/Obrisi")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Obrisi(int materijalId, int projektId)
    {
        if (_korisnik.Id is not int vlasnikId)
            return RedirectToAction("Prijava", "Racun");

        var rezultat = await _materijali.ObrisiAsync(materijalId, vlasnikId);

        return rezultat.Uspjeh
            ? NatragSPorukom(projektId, "Materijal je obrisan.")
            : NatragSGreskom(projektId, rezultat.Greska!);
    }

    private IActionResult NatragSPorukom(int projektId, string poruka)
    {
        TempData["Poruka"] = poruka;
        return RedirectToAction(nameof(Projekt), new { projektId });
    }

    private IActionResult NatragSGreskom(int projektId, string poruka)
    {
        TempData["Greska"] = poruka;
        return RedirectToAction(nameof(Projekt), new { projektId });
    }
}
