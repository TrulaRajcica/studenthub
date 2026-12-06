using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Projekti;

/// <summary>
/// Citanje projekata. Namjerno odvojeno od pisanja (ISP) - pogledi koji samo
/// prikazuju liste ne trebaju znati nista o stvaranju i izmjeni projekata.
/// </summary>
public interface IProjektCitanje
{
    Task<int> BrojObjavljenihAsync();

    Task<IReadOnlyList<Projekt>> DohvatiObjavljeneAsync(int stranica, int poStranici);

    /// <summary>Projekt za javni prikaz, ili null ako ne postoji, nije objavljen ili je obrisan.</summary>
    Task<Projekt?> DohvatiJavniAsync(int id);

    Task PovecajBrojPregledaAsync(int id);
}
