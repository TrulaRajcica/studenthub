namespace StudentHub.Web.Services.Vjestine;

/// <summary>Ishod spremanja vjestina: uspjeh ili poruka koja se prikazuje korisniku.</summary>
public record RezultatVjestina(bool Uspjeh, string? Greska)
{
    public static readonly RezultatVjestina Ok = new(true, null);
    public static RezultatVjestina Problem(string poruka) => new(false, poruka);
}

/// <summary>Vjestine koje je korisnik odabrao, zajedno s posljedicom za preporuke.</summary>
public record SazetakVjestina(IReadOnlyList<VjestinaStavka> Odabrane)
{
    /// <summary>
    /// Kriterij TIM4-59: profil bez vjestina ne ulazi u preporuke suradnika.
    /// Pravilo zivi ovdje, na jednom mjestu, a ne u svakom pogledu koji prikazuje upozorenje.
    /// </summary>
    public bool UlaziUPreporuke => Odabrane.Count > 0;
}

/// <summary>
/// Samo citanje korisnikovih vjestina. Profil ga koristi za prikaz i ne mora ovisiti o spremanju (ISP).
/// </summary>
public interface IVjestineKorisnikaCitanje
{
    Task<SazetakVjestina> DohvatiAsync(int korisnikId);
}

/// <summary>Promjena korisnikovih vjestina: dodavanje i uklanjanje u jednom spremanju (TIM4-72).</summary>
public interface IVjestineKorisnikaUredivanje
{
    /// <summary>
    /// Postavlja tocno ovaj skup vjestina: nove se dodaju, izostavljene uklanjaju.
    /// Prazan skup je dopusten (korisnik moze ukloniti sve), uz posljedicu opisanu u <see cref="SazetakVjestina"/>.
    /// </summary>
    Task<RezultatVjestina> SpremiAsync(int korisnikId, IReadOnlyCollection<int> vjestinaIds);
}
