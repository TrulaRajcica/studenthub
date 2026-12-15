using StudentHub.Web.ViewModels;

namespace StudentHub.Web.Services.Suradnja.Ponude;

/// <summary>
/// Citanje oglasa i ponuda za prikaz. Odvojeno od slanja i povlacenja (ISP):
/// stranica projekta samo prikazuje, pa ne treba nijednu metodu koja mijenja ponude.
/// </summary>
public interface IPonudeCitanje
{
    /// <summary>Otvoreni oglasi projekta i sve sto pogled treba da zna smije li korisnik poslati ponudu.</summary>
    Task<OglasiZaSuradnjuVm> ZaProjektAsync(int projektId, int? trenutniKorisnikId);

    /// <summary>Ponude koje je korisnik poslao, najnovija prva.</summary>
    Task<IReadOnlyList<MojaPonudaVm>> MojePonudeAsync(int kandidatId);
}
