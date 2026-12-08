namespace StudentHub.Web.Services.Racun;

/// <summary>Podaci za novi racun. Uloga namjerno nije ovdje: novi racun je uvijek student.</summary>
public record PodaciRegistracije(string Ime, string Prezime, string Email, string Lozinka);

/// <summary>Registracija novog korisnika (TIM4-5). Odvojeno od prijave: razliciti razlozi za promjenu (ISP, SRP).</summary>
public interface IRegistracija
{
    Task<RezultatRacuna> RegistrirajAsync(PodaciRegistracije podaci);
}
