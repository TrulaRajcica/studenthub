using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Services.Profil.Privatnost.Prikaz;

namespace StudentHub.Web.Services.Profil.Privatnost;

/// <summary>
/// Trazi po imenu i prezimenu. Namjerno ne trazi po e-mailu: inace bi se skriveni e-mail
/// mogao otkriti pogadanjem ("pronadi korisnika ciji e-mail pocinje na ...").
/// </summary>
public class PretragaKorisnikaServis : IPretragaKorisnika
{
    private const int NajviseRezultata = 50;

    private readonly StudentHubDbContext _db;
    private readonly ISastavljacPrikaza _sastavljac;

    public PretragaKorisnikaServis(StudentHubDbContext db, ISastavljacPrikaza sastavljac)
    {
        _db = db;
        _sastavljac = sastavljac;
    }

    public async Task<IReadOnlyList<IPrikazProfila>> TraziAsync(string? upit, int? gledateljId)
    {
        var trazeno = (upit ?? "").Trim();
        if (trazeno.Length == 0) return Array.Empty<IPrikazProfila>();

        // LIKE (za razliku od Contains) ne razlikuje velika i mala slova; posebne znakove neutraliziramo.
        var uzorak = "%" + trazeno.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

        var kandidati = await _db.Korisnici
            .AsNoTracking()
            .Where(k => EF.Functions.Like(k.Ime + " " + k.Prezime, uzorak, "\\"))
            .OrderBy(k => k.Prezime).ThenBy(k => k.Ime)
            .Take(NajviseRezultata)
            .ToListAsync();

        var rezultat = new List<IPrikazProfila>();
        foreach (var k in kandidati)
        {
            // Profil koji gledatelj ne smije vidjeti ne pojavljuje se u rezultatima.
            var pregled = await _sastavljac.SastaviAsync(k, gledateljId);
            if (pregled.Prikaz is not null) rezultat.Add(pregled.Prikaz);
        }
        return rezultat;
    }
}
