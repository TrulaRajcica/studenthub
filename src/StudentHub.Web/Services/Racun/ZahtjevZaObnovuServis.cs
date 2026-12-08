using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StudentHub.Web.Data;
using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Racun;

/// <summary>
/// Stvara poveznicu za obnovu lozinke i salje je e-mailom. Ne zna kako se e-mail salje (IEmailPosiljatelj),
/// kako nastaje token (IGeneratorTokena) ni koliko je sati (TimeProvider): sve dobiva izvana (DIP).
/// </summary>
public class ZahtjevZaObnovuServis : IZahtjevZaObnovu
{
    private readonly StudentHubDbContext _db;
    private readonly IGeneratorTokena _generator;
    private readonly IEmailPosiljatelj _email;
    private readonly TimeProvider _vrijeme;
    private readonly ObnovaLozinkeOpcije _opcije;
    private readonly ILogger<ZahtjevZaObnovuServis> _log;

    public ZahtjevZaObnovuServis(
        StudentHubDbContext db,
        IGeneratorTokena generator,
        IEmailPosiljatelj email,
        TimeProvider vrijeme,
        IOptions<ObnovaLozinkeOpcije> opcije,
        ILogger<ZahtjevZaObnovuServis> log)
    {
        _db = db;
        _generator = generator;
        _email = email;
        _vrijeme = vrijeme;
        _opcije = opcije.Value;
        _log = log;
    }

    public async Task<RezultatRacuna> ZatraziAsync(string email, Func<string, string> izradiPoveznicu)
    {
        var normaliziran = NormalizacijaEmaila.Normaliziraj(email);
        var korisnik = await _db.Korisnici.AsNoTracking().FirstOrDefaultAsync(k => k.Email == normaliziran);

        // Isti odgovor kao da je sve proslo: ne otkrivamo koji e-mailovi imaju racun.
        if (korisnik is null) return RezultatRacuna.Ok;

        var sada = _vrijeme.GetUtcNow().UtcDateTime;
        var token = _generator.NoviToken();

        // Vrijedi samo najnovija poveznica: stare, neiskoristene brisemo.
        var stare = await _db.ZahtjeviZaObnovu
            .Where(z => z.KorisnikId == korisnik.Id && z.DatumKoristenja == null)
            .ToListAsync();
        _db.ZahtjeviZaObnovu.RemoveRange(stare);

        _db.ZahtjeviZaObnovu.Add(new ZahtjevZaObnovuLozinke
        {
            KorisnikId = korisnik.Id,
            TokenHash = _generator.Sazmi(token),
            DatumKreiranja = sada,
            DatumIsteka = sada.AddMinutes(_opcije.ValjanostMinuta)
        });
        await _db.SaveChangesAsync();

        try
        {
            await _email.PosaljiAsync(new PorukaEmaila(
                korisnik.Email,
                "StudentHub: obnova lozinke",
                SastaviTekst(korisnik.Ime, izradiPoveznicu(token))));
        }
        catch (EmailNijePoslanException ex)
        {
            // Neuspjelo slanje se biljezi i prikazuje korisniku (kriterij TIM4-188).
            _log.LogError(ex, "Slanje e-maila za obnovu lozinke nije uspjelo (korisnik {KorisnikId}).", korisnik.Id);
            return RezultatRacuna.Problem(null, "E-mail s poveznicom nismo uspjeli poslati. Pokušaj ponovno malo kasnije.");
        }

        return RezultatRacuna.Ok;
    }

    private string SastaviTekst(string ime, string poveznica) =>
        $"Bok {ime},\n\n" +
        "netko je zatražio obnovu lozinke za tvoj StudentHub račun. Ako si to bio ti, otvori poveznicu:\n\n" +
        $"{poveznica}\n\n" +
        $"Poveznica vrijedi {_opcije.ValjanostMinuta} minuta i može se iskoristiti samo jednom. " +
        "Ako nisi tražio obnovu lozinke, slobodno zanemari ovu poruku: tvoja lozinka ostaje ista.\n\n" +
        "StudentHub";
}
