using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Projekti.Uredivanje.Obavijesti;

/// <summary>
/// Drugi pretplatnik na isti dogadaj: upisuje datum zadnje izmjene, koji se onda
/// vidi na stranici projekta i u popisu mojih projekata.
///
/// Namjerno nije dio spremanja u fasadi: fasada zna sto se mijenja, a ne i tko
/// se za to zanima. Zato dva pretplatnika rade dvije potpuno razlicite stvari
/// nad istim dogadajem, a nijedan ne zna za drugoga.
/// </summary>
public class OsvjeziDatumIzmjene : IPretplatnikNaPromjenuProjekta
{
    private readonly StudentHubDbContext _db;

    public OsvjeziDatumIzmjene(StudentHubDbContext db) => _db = db;

    public Task ObavijestiAsync(PromjenaProjekta promjena) =>
        _db.Projekti
            .Where(p => p.Id == promjena.ProjektId)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.DatumZadnjeIzmjene, promjena.Trenutak));
}
