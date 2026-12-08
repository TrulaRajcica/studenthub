using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models.ViewModels;

namespace StudentHub.Web.Services.Feedback;

/// <summary>
/// Jedina odgovornost: sastaviti ono sto stranica projekta treba za prikaz feedbacka
/// (TIM4-103, TIM4-104, TIM4-168). Ne mijenja nista.
/// </summary>
public class FeedbackCitanjeServis : IFeedbackCitanje
{
    private readonly StudentHubDbContext _db;

    public FeedbackCitanjeServis(StudentHubDbContext db) => _db = db;

    public async Task<FeedbackProjektaVm?> DohvatiZaProjektAsync(
        int projektId, int? trenutniKorisnikId, int? filtarOcjena)
    {
        var projekt = await _db.Projekti
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == projektId);

        if (projekt is null) return null;

        // TIM4-144: obrisani komentari se ne prikazuju i ne broje se u ukupnom broju.
        var upit = _db.Feedbackovi
            .AsNoTracking()
            .Where(f => f.ProjektId == projektId && !f.JeObrisan);

        var ukupno = await upit.CountAsync();

        if (filtarOcjena is >= 1 and <= 5)
            upit = upit.Where(f => f.Ocjena == filtarOcjena);

        var komentari = await upit
            .Include(f => f.Autor)
            .Include(f => f.Odgovori.Where(o => !o.JeObrisan)).ThenInclude(o => o.Autor)
            .OrderByDescending(f => f.DatumKreiranja)
            .ToListAsync();

        var vecOcijenio = trenutniKorisnikId is int kid
                          && await _db.Feedbackovi.AnyAsync(f =>
                                 f.ProjektId == projektId && f.AutorId == kid && !f.JeObrisan);

        var vm = new FeedbackProjektaVm
        {
            ProjektId = projekt.Id,
            ProjektNaziv = projekt.Naziv,
            ProsjecnaOcjena = projekt.ProsjecnaOcjena,
            BrojOcjena = projekt.BrojOcjena,
            Komentari = komentari,
            UkupnoKomentara = ukupno,
            FiltarOcjena = filtarOcjena is >= 1 and <= 5 ? filtarOcjena : null,
            KorisnikJePrijavljen = trenutniKorisnikId.HasValue,
            VecOcijenio = vecOcijenio,
            JeVlasnikProjekta = trenutniKorisnikId == projekt.VlasnikId,
            TrenutniKorisnikId = trenutniKorisnikId
        };

        if (vm.SmijeOstaviti)
            vm.Obrazac = new UnosFeedbackaVm { ProjektId = projektId };

        return vm;
    }

    public Task<Models.Feedback?> DohvatiVlastitiAsync(int feedbackId, int autorId) =>
        _db.Feedbackovi
            .AsNoTracking()
            .Include(f => f.Projekt)
            .FirstOrDefaultAsync(f => f.Id == feedbackId && f.AutorId == autorId && !f.JeObrisan);
}
