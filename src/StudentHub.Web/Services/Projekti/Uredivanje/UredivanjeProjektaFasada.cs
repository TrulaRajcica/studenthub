using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Projekti.Uredivanje.Obavijesti;
using StudentHub.Web.Services.Projekti.Uredivanje.Pravila;

namespace StudentHub.Web.Services.Projekti.Uredivanje;

/// <summary>
/// Oblikovni obrazac: FACADE (strukturni).
/// Problem: uredivanje projekta dira tri odvojena podsustava - pravila izmjene,
/// bazu i pretplatnike na promjenu. Da ih zove kontroler, morao bi znati njihov
/// redoslijed i sto se radi kad jedan zakaze.
/// Rjesenje: jedno jednostavno sucelje prema van. Kontroler zove PrimijeniAsync
/// i dobiva rezultat; sve ispod toga je sakriveno.
///
/// Fasada ne racuna i ne odlucuje umjesto podsustava: pravila i dalje odlucuju je li
/// izmjena dopustena, a pretplatnici sto se dogada poslije. Fasada samo slaze redoslijed.
/// </summary>
public class UredivanjeProjektaFasada : IUredivanjeProjekta
{
    private readonly StudentHubDbContext _db;
    private readonly IEnumerable<IPraviloIzmjeneProjekta> _pravila;
    private readonly IEnumerable<IPretplatnikNaPromjenuProjekta> _pretplatnici;
    private readonly ILogger<UredivanjeProjektaFasada> _log;

    public UredivanjeProjektaFasada(StudentHubDbContext db,
                                    IEnumerable<IPraviloIzmjeneProjekta> pravila,
                                    IEnumerable<IPretplatnikNaPromjenuProjekta> pretplatnici,
                                    ILogger<UredivanjeProjektaFasada> log)
    {
        _db = db;
        _pravila = pravila;
        _pretplatnici = pretplatnici;
        _log = log;
    }

    public Task<Projekt?> DohvatiZaUredivanjeAsync(int projektId, int vlasnikId) =>
        _db.Projekti
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == projektId && p.VlasnikId == vlasnikId && !p.JeObrisan);

    public async Task<RezultatProjekta> PrimijeniAsync(IzmjenaProjekta izmjena)
    {
        // 1. vlasnistvo: tudi projekt se ponasa kao da ne postoji
        var projekt = await _db.Projekti
            .FirstOrDefaultAsync(p => p.Id == izmjena.ProjektId
                                   && p.VlasnikId == izmjena.VlasnikId
                                   && !p.JeObrisan);

        if (projekt is null)
            return RezultatProjekta.Problem("Projekt", "Projekt ne postoji ili nije tvoj.");

        // 2. pravila izmjene
        foreach (var pravilo in _pravila)
        {
            var greska = await pravilo.ProvjeriAsync(izmjena, _db);
            if (greska is not null)
                return RezultatProjekta.Problem(pravilo.Polje, greska);
        }

        // 3. spremanje, ali samo ako se nesto stvarno promijenilo
        var promijenjena = PromijenjenaPolja(projekt, izmjena);
        if (promijenjena.Count == 0)
            return RezultatProjekta.Ok(projekt.Id);

        projekt.Naziv = izmjena.Naziv;
        projekt.Opis = izmjena.Opis;
        projekt.KategorijaId = izmjena.KategorijaId;
        await _db.SaveChangesAsync();

        // 4. obavijest pretplatnicima
        await ObjaviAsync(new PromjenaProjekta(projekt.Id, izmjena.VlasnikId, promijenjena, DateTime.UtcNow));

        return RezultatProjekta.Ok(projekt.Id);
    }

    private static List<string> PromijenjenaPolja(Projekt projekt, IzmjenaProjekta izmjena)
    {
        var polja = new List<string>();

        if (projekt.Naziv != izmjena.Naziv) polja.Add("naziv");
        if (projekt.Opis != izmjena.Opis) polja.Add("opis");
        if (projekt.KategorijaId != izmjena.KategorijaId) polja.Add("kategorija");

        return polja;
    }

    /// <summary>
    /// Pretplatnici po ugovoru ne bacaju iznimku, ali fasada se na to ne oslanja:
    /// izmjena je vec spremljena, pa greska u nuspojavi ne smije doci do korisnika.
    /// </summary>
    private async Task ObjaviAsync(PromjenaProjekta promjena)
    {
        foreach (var pretplatnik in _pretplatnici)
        {
            try
            {
                await pretplatnik.ObavijestiAsync(promjena);
            }
            catch (Exception ex)
            {
                _log.LogWarning(ex, "Pretplatnik {Pretplatnik} nije obradio promjenu projekta {ProjektId}.",
                                pretplatnik.GetType().Name, promjena.ProjektId);
            }
        }
    }
}
