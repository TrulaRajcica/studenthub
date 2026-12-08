using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Racun;

/// <summary>
/// Sesija u prijavnom cookieju. Jedino mjesto koje zna koji se claimovi upisuju pri prijavi:
/// ClaimsTrenutniKorisnik ih cita (NameIdentifier), a layout prikazuje ime (Name).
/// </summary>
public class CookieSesijaKorisnika : ISesijaKorisnika
{
    private readonly IHttpContextAccessor _http;

    public CookieSesijaKorisnika(IHttpContextAccessor http) => _http = http;

    public Task PrijaviAsync(Korisnik korisnik)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, korisnik.Id.ToString()),
            new(ClaimTypes.Name, korisnik.PunoIme),
            new(ClaimTypes.Email, korisnik.Email),
            new(ClaimTypes.Role, korisnik.Uloga.ToString())
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        return Kontekst().SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }

    public Task OdjaviAsync() =>
        Kontekst().SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

    private HttpContext Kontekst() =>
        _http.HttpContext ?? throw new InvalidOperationException("Nema aktivnog HTTP zahtjeva.");
}
