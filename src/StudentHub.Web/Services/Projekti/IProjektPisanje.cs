using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Projekti;

/// <summary>Stvaranje i izmjena projekata. Odvojeno od citanja (ISP).</summary>
public interface IProjektPisanje
{
    /// <summary>
    /// Stvara projekt. Vraca gresku umjesto iznimke kad pravilo nije ispunjeno,
    /// da kontroler poruku moze prikazati uz polje obrasca.
    /// </summary>
    Task<RezultatProjekta> StvoriAsync(NoviProjekt podaci, int vlasnikId);
}

/// <summary>Podaci potrebni za stvaranje projekta, neovisni o obrascu i o bazi.</summary>
public record NoviProjekt(string Naziv, string Opis, int KategorijaId, bool Objavi);

public record RezultatProjekta(bool Uspjeh, int? ProjektId, string? Polje, string? Greska)
{
    public static RezultatProjekta Ok(int id) => new(true, id, null, null);
    public static RezultatProjekta Problem(string polje, string poruka) => new(false, null, polje, poruka);
}
