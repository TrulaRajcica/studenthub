using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;

namespace StudentHub.Web.Services;

/// <summary>
/// Stvarna implementacija ITrenutniKorisnik: korisnika cita iz prijavnog cookieja (TIM4-137).
/// Zamijenila je privremenu implementaciju koja je korisnika cuvala u sessionu.
/// </summary>
public class ClaimsTrenutniKorisnik : ITrenutniKorisnik
{
    private readonly IHttpContextAccessor _http;
    private readonly StudentHubDbContext _db;

    public ClaimsTrenutniKorisnik(IHttpContextAccessor http, StudentHubDbContext db)
    {
        _http = http;
        _db = db;
    }

    public int? Id
    {
        get
        {
            // Id je upisan u cookie pri prijavi (RacunController.Prijava kao NameIdentifier)
            var vrijednost = _http.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(vrijednost, out var id) ? id : null;
        }
    }

    public async Task<Korisnik?> DohvatiAsync()
    {
        var id = Id;
        if (id is null) return null;

        return await _db.Korisnici.AsNoTracking().FirstOrDefaultAsync(k => k.Id == id);
    }
}
