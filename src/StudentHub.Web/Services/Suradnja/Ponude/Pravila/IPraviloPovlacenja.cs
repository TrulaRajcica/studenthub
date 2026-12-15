using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Suradnja.Ponude.Pravila;

/// <summary>
/// Jedno pravilo pri povlacenju vlastite ponude (TIM4-68).
/// Baza mu ne treba: sve sto provjerava stoji u samoj ponudi, pa je i ne trazi (ISP).
/// Ugovor je isti kao kod slanja: poruka ili null, bez iznimaka i bez promjena.
/// </summary>
public interface IPraviloPovlacenja
{
    Task<string?> ProvjeriAsync(Ponuda ponuda, int kandidatId);
}
