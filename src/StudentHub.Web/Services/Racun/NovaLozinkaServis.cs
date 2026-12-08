using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Racun;

/// <summary>
/// Provjerava poveznicu za obnovu i postavlja novu lozinku. Pravila lozinke dobiva iz IProvjeraLozinke
/// (ista kao pri registraciji), hashiranje iz IHashLozinke, a vrijeme iz TimeProvider (DIP).
/// </summary>
public class NovaLozinkaServis : IPostavljanjeNoveLozinke
{
    private static readonly RezultatRacuna NevaljanaPoveznica =
        RezultatRacuna.Problem(null, "Poveznica je neispravna ili je istekla. Zatraži novu.");

    private readonly StudentHubDbContext _db;
    private readonly IGeneratorTokena _generator;
    private readonly IHashLozinke _hash;
    private readonly IProvjeraLozinke _lozinke;
    private readonly TimeProvider _vrijeme;

    public NovaLozinkaServis(
        StudentHubDbContext db,
        IGeneratorTokena generator,
        IHashLozinke hash,
        IProvjeraLozinke lozinke,
        TimeProvider vrijeme)
    {
        _db = db;
        _generator = generator;
        _hash = hash;
        _lozinke = lozinke;
        _vrijeme = vrijeme;
    }

    public async Task<bool> JeValjanaAsync(string? token) =>
        await NadjiValjanZahtjevAsync(token) is not null;

    public async Task<RezultatRacuna> PostaviAsync(string? token, string novaLozinka)
    {
        var zahtjev = await NadjiValjanZahtjevAsync(token);
        if (zahtjev is null) return NevaljanaPoveznica;

        // Prvo token, pa lozinka: pogresna lozinka ne smije potrositi poveznicu, korisnik ponovno unosi.
        var greske = _lozinke.Provjeri(novaLozinka);
        if (greske.Count > 0)
            return RezultatRacuna.Problem("Lozinka", greske[0]);

        var sada = _vrijeme.GetUtcNow().UtcDateTime;

        await using var transakcija = await _db.Database.BeginTransactionAsync();

        // Token se "preuzima" jednim uvjetnim UPDATE-om: ako dva zahtjeva stignu istodobno,
        // samo jedan od njih vidi redak kao neiskoristen i dobije pravo promijeniti lozinku.
        var preuzeto = await _db.ZahtjeviZaObnovu
            .Where(z => z.Id == zahtjev.Id && z.DatumKoristenja == null)
            .ExecuteUpdateAsync(s => s.SetProperty(z => z.DatumKoristenja, (DateTime?)sada));
        if (preuzeto == 0) return NevaljanaPoveznica;

        var noviHash = _hash.Hash(novaLozinka);
        await _db.Korisnici
            .Where(k => k.Id == zahtjev.KorisnikId)
            .ExecuteUpdateAsync(s => s.SetProperty(k => k.LozinkaHash, noviHash));

        // Ostale poveznice istog korisnika vise ne vrijede.
        await _db.ZahtjeviZaObnovu
            .Where(z => z.KorisnikId == zahtjev.KorisnikId && z.DatumKoristenja == null)
            .ExecuteUpdateAsync(s => s.SetProperty(z => z.DatumKoristenja, (DateTime?)sada));

        await transakcija.CommitAsync();
        return RezultatRacuna.Ok;
    }

    private async Task<ZahtjevZaObnovuLozinke?> NadjiValjanZahtjevAsync(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;

        var sazetak = _generator.Sazmi(token);
        var zahtjev = await _db.ZahtjeviZaObnovu.AsNoTracking().FirstOrDefaultAsync(z => z.TokenHash == sazetak);

        // Rok i iskoristenost provjeravamo u C#, ne u SQL-u: izbjegava razlike u usporedbi datuma kao teksta u SQLite-u.
        var sada = _vrijeme.GetUtcNow().UtcDateTime;
        return zahtjev is not null && zahtjev.DatumKoristenja is null && zahtjev.DatumIsteka > sada
            ? zahtjev
            : null;
    }
}
