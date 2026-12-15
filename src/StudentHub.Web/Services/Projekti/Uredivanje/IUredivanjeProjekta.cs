using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Projekti.Uredivanje;

/// <summary>
/// Uredivanje postojeceg projekta (TIM4-55).
/// Usko sucelje: koristi ga samo vlasnik na svojoj stranici, pa ga ne vuku na sebe
/// ni javni popis projekata ni unos novog projekta (ISP).
/// </summary>
public interface IUredivanjeProjekta
{
    /// <summary>Projekt za obrazac uredivanja, ili null ako ne postoji ili nije trazitelja.</summary>
    Task<Projekt?> DohvatiZaUredivanjeAsync(int projektId, int vlasnikId);

    /// <summary>Provodi cijelu izmjenu: pravila, spremanje i obavijesti. Nikad ne baca iznimku na pogresan unos.</summary>
    Task<RezultatProjekta> PrimijeniAsync(IzmjenaProjekta izmjena);
}
