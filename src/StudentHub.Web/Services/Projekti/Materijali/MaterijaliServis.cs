using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Pohrana;

namespace StudentHub.Web.Services.Projekti.Materijali;

/// <summary>
/// Dodavanje i brisanje demonstracijskih materijala (TIM4-61).
/// Servis ne zna kako se datoteka fizicki sprema (IPohranaDatoteka) ni koja
/// ogranicenja vrijede (IPraviloDatoteke) - oboje dobiva izvana.
/// </summary>
public class MaterijaliServis : IMaterijaliProjekta
{
    private readonly StudentHubDbContext _db;
    private readonly IPohranaDatoteka _pohrana;
    private readonly IEnumerable<IPraviloDatoteke> _pravila;

    private const string Mapa = "materijali";

    public MaterijaliServis(StudentHubDbContext db, IPohranaDatoteka pohrana, IEnumerable<IPraviloDatoteke> pravila)
    {
        _db = db;
        _pohrana = pohrana;
        _pravila = pravila;
    }

    public Task<Projekt?> DohvatiZaVlasnikaAsync(int projektId, int vlasnikId) =>
        _db.Projekti
            .Include(p => p.Materijali.OrderBy(m => m.Redoslijed))
            .FirstOrDefaultAsync(p => p.Id == projektId && p.VlasnikId == vlasnikId && !p.JeObrisan);

    public async Task<RezultatMaterijala> DodajDatotekuAsync(int projektId, int vlasnikId,
                                                             Stream sadrzaj, string naziv, long velicina)
    {
        var projekt = await DohvatiZaVlasnikaAsync(projektId, vlasnikId);
        if (projekt is null) return RezultatMaterijala.Problem("Projekt ne postoji ili nije tvoj.");

        var predlozena = new PredlozenaDatoteka(naziv, velicina);
        foreach (var pravilo in _pravila)
        {
            var greska = pravilo.Provjeri(predlozena);
            if (greska is not null) return RezultatMaterijala.Problem(greska);
        }

        var spremljena = await _pohrana.SpremiAsync(sadrzaj, naziv, Mapa);

        _db.Materijali.Add(new DemoMaterijal
        {
            ProjektId = projektId,
            Tip = TipPoNastavku(spremljena.NazivDatoteke),
            Url = spremljena.Url,
            NazivDatoteke = spremljena.NazivDatoteke,
            Redoslijed = await SljedeciRedoslijedAsync(projektId)
        });

        await _db.SaveChangesAsync();
        return RezultatMaterijala.Ok;
    }

    public async Task<RezultatMaterijala> DodajPoveznicuAsync(int projektId, int vlasnikId, string poveznica, string? opis)
    {
        var projekt = await DohvatiZaVlasnikaAsync(projektId, vlasnikId);
        if (projekt is null) return RezultatMaterijala.Problem("Projekt ne postoji ili nije tvoj.");

        if (!Uri.TryCreate(poveznica, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            return RezultatMaterijala.Problem("Poveznica mora počinjati s http:// ili https://.");

        _db.Materijali.Add(new DemoMaterijal
        {
            ProjektId = projektId,
            Tip = TipMaterijala.Repozitorij,
            Url = uri.ToString(),
            NazivDatoteke = string.IsNullOrWhiteSpace(opis) ? uri.Host : opis.Trim(),
            Redoslijed = await SljedeciRedoslijedAsync(projektId)
        });

        await _db.SaveChangesAsync();
        return RezultatMaterijala.Ok;
    }

    public async Task<RezultatMaterijala> ZamijeniDatotekuAsync(int materijalId, int vlasnikId,
                                                                Stream sadrzaj, string naziv, long velicina)
    {
        var materijal = await MojAsync(materijalId, vlasnikId);
        if (materijal is null) return RezultatMaterijala.Problem("Materijal ne postoji ili nije tvoj.");

        if (materijal.Tip == TipMaterijala.Repozitorij)
            return RezultatMaterijala.Problem("Poveznica se ne zamjenjuje datotekom. Obriši je i dodaj novu.");

        var predlozena = new PredlozenaDatoteka(naziv, velicina);
        foreach (var pravilo in _pravila)
        {
            var greska = pravilo.Provjeri(predlozena);
            if (greska is not null) return RezultatMaterijala.Problem(greska);
        }

        // nova se sprema prije brisanja stare: ako spremanje padne, stara ostaje netaknuta
        var spremljena = await _pohrana.SpremiAsync(sadrzaj, naziv, Mapa);
        var staraDatoteka = materijal.Url;

        materijal.Url = spremljena.Url;
        materijal.NazivDatoteke = spremljena.NazivDatoteke;
        materijal.Tip = TipPoNastavku(spremljena.NazivDatoteke);
        await _db.SaveChangesAsync();

        await _pohrana.ObrisiAsync(staraDatoteka);
        return RezultatMaterijala.Ok;
    }

    public async Task<RezultatMaterijala> ObrisiAsync(int materijalId, int vlasnikId)
    {
        var materijal = await MojAsync(materijalId, vlasnikId);
        if (materijal is null) return RezultatMaterijala.Problem("Materijal ne postoji ili nije tvoj.");

        if (materijal.Tip != TipMaterijala.Repozitorij)
            await _pohrana.ObrisiAsync(materijal.Url);

        _db.Materijali.Remove(materijal);
        await _db.SaveChangesAsync();
        return RezultatMaterijala.Ok;
    }

    /// <summary>Materijal, ali samo ako projekt pripada trazitelju. Tudi materijal se ponasa kao da ne postoji.</summary>
    private Task<DemoMaterijal?> MojAsync(int materijalId, int vlasnikId) =>
        _db.Materijali
            .Include(m => m.Projekt)
            .FirstOrDefaultAsync(m => m.Id == materijalId
                                   && m.Projekt!.VlasnikId == vlasnikId
                                   && !m.Projekt!.JeObrisan);

    private async Task<int> SljedeciRedoslijedAsync(int projektId) =>
        await _db.Materijali.Where(m => m.ProjektId == projektId)
                            .Select(m => (int?)m.Redoslijed)
                            .MaxAsync() is int zadnji ? zadnji + 1 : 1;

    private static TipMaterijala TipPoNastavku(string naziv) =>
        Path.GetExtension(naziv).ToLowerInvariant() switch
        {
            ".mp4"  => TipMaterijala.Video,
            ".pdf"  => TipMaterijala.Pdf,
            _       => TipMaterijala.Slika
        };
}
