namespace StudentHub.Web.Services.Profil;

/// <summary>Ishod operacije nad profilom: uspjeh ili poruka koja se prikazuje korisniku.</summary>
public record RezultatProfila(bool Uspjeh, string? Greska)
{
    public static readonly RezultatProfila Ok = new(true, null);
    public static RezultatProfila Problem(string poruka) => new(false, poruka);
}
