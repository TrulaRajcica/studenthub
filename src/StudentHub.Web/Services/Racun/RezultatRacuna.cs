namespace StudentHub.Web.Services.Racun;

/// <summary>
/// Ishod operacije nad racunom. Polje je naziv polja obrasca na koje se greska odnosi
/// (npr. "Email"), ili null za opcu gresku; kontroler time zna gdje prikazati poruku.
/// </summary>
public record RezultatRacuna(bool Uspjeh, string? Polje, string? Greska)
{
    public static readonly RezultatRacuna Ok = new(true, null, null);
    public static RezultatRacuna Problem(string? polje, string poruka) => new(false, polje, poruka);
}
