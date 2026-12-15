using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.ViewModels;

namespace StudentHub.Web.Services.Suradnja.Ponude;

/// <summary>Jedina odgovornost: sastaviti prikaz oglasa i ponuda (TIM4-68). Nista ne mijenja.</summary>
public class PonudeCitanjeServis : IPonudeCitanje
{
    private readonly StudentHubDbContext _db;

    public PonudeCitanjeServis(StudentHubDbContext db) => _db = db;

    public async Task<OglasiZaSuradnjuVm> ZaProjektAsync(int projektId, int? trenutniKorisnikId)
    {
        var projekt = await _db.Projekti.AsNoTracking().FirstOrDefaultAsync(p => p.Id == projektId);
        if (projekt is null) return new OglasiZaSuradnjuVm { ProjektId = projektId };

        var oglasi = await _db.Oglasi
            .AsNoTracking()
            .Include(o => o.TrazeneVjestine).ThenInclude(v => v.Vjestina)
            .Where(o => o.ProjektId == projektId && o.Status == StatusOglasa.Otvoren)
            .OrderByDescending(o => o.DatumObjave)
            .ToListAsync();

        var mojiOglasi = trenutniKorisnikId is int kid
            ? await _db.Ponude.AsNoTracking()
                .Where(p => p.KandidatId == kid
                         && p.Status == StatusPonude.NaCekanju
                         && oglasi.Select(o => o.Id).Contains(p.OglasId))
                .Select(p => p.OglasId)
                .ToListAsync()
            : [];

        var jeClan = trenutniKorisnikId is int cid
                     && await _db.ClanoviTima.AnyAsync(c => c.ProjektId == projektId && c.KorisnikId == cid);

        return new OglasiZaSuradnjuVm
        {
            ProjektId = projektId,
            KorisnikJePrijavljen = trenutniKorisnikId.HasValue,
            JeVlasnikProjekta = trenutniKorisnikId == projekt.VlasnikId,
            JeClanTima = jeClan,
            Oglasi = oglasi.Select(o => new StavkaOglasa(o, mojiOglasi.Contains(o.Id))).ToList()
        };
    }

    public async Task<IReadOnlyList<MojaPonudaVm>> MojePonudeAsync(int kandidatId) =>
        await _db.Ponude
            .AsNoTracking()
            .Include(p => p.Oglas!).ThenInclude(o => o.Projekt)
            .Where(p => p.KandidatId == kandidatId)
            .OrderByDescending(p => p.DatumSlanja)
            .Select(p => new MojaPonudaVm
            {
                PonudaId = p.Id,
                ProjektId = p.Oglas!.ProjektId,
                NazivProjekta = p.Oglas.Projekt!.Naziv,
                NazivUloge = p.Oglas.NazivUloge,
                Poruka = p.Poruka,
                Status = p.Status,
                DatumSlanja = p.DatumSlanja
            })
            .ToListAsync();
}
