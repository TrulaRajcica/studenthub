using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Projekti;

/// <summary>
/// Zivotni ciklus vec postojeceg projekta: status, vidljivost i brisanje (TIM4-63).
/// Odvojeno od IProjektCitanje i IProjektPisanje jer te operacije koristi samo
/// vlasnik na svojoj stranici, a ne i javni dio aplikacije (ISP).
/// </summary>
public interface IUpravljanjeProjektom
{
    Task<RezultatProjekta> PromijeniStatusAsync(int projektId, int vlasnikId, StatusProjekta noviStatus);

    /// <summary>Objavljuje skicu ili povlaci objavljeni projekt natrag u skicu.</summary>
    Task<RezultatProjekta> PostaviVidljivostAsync(int projektId, int vlasnikId, bool objavljen);

    /// <summary>Soft delete: projekt ostaje u bazi, ali nestaje sa svih lista.</summary>
    Task<RezultatProjekta> ObrisiAsync(int projektId, int vlasnikId);
}
