using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Racun;

/// <summary>Provjera e-maila i lozinke pri prijavi (TIM4-137). Ne otvara sesiju: to radi ISesijaKorisnika.</summary>
public interface IAutentifikacija
{
    /// <summary>Vraca korisnika ako su e-mail i lozinka tocni, inace null (bez razlike izmedu dva slucaja).</summary>
    Task<Korisnik?> ProvjeriAsync(string email, string lozinka);
}
