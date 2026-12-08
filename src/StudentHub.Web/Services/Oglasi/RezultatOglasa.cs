namespace StudentHub.Web.Services.Oglasi;

/// <summary>Ishod operacije nad oglasom: uspjeh ili poruka uz polje obrasca.</summary>
public record RezultatOglasa(bool Uspjeh, int? OglasId, string? Polje, string? Greska)
{
    public static RezultatOglasa Ok(int id) => new(true, id, null, null);
    public static RezultatOglasa Problem(string polje, string poruka) => new(false, null, polje, poruka);
}
