namespace StudentHub.Web.Services.Suradnja.Ponude;

/// <summary>Ishod obrade ponude: uspjeh ili poruka uz polje obrasca.</summary>
public record RezultatPonude(bool Uspjeh, int? PonudaId, string? Polje, string? Greska)
{
    public static RezultatPonude Ok(int id) => new(true, id, null, null);
    public static RezultatPonude Problem(string polje, string poruka) => new(false, null, polje, poruka);
}
