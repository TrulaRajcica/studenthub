namespace StudentHub.Web.Services.Projekti.Materijali;

/// <summary>Podaci o datoteci koju korisnik pokusava dodati, bez ovisnosti o ASP.NET tipovima.</summary>
public record PredlozenaDatoteka(string Naziv, long Velicina);

/// <summary>
/// Jedno ogranicenje nad uploadanom datotekom. Vraca null ako je sve u redu,
/// inace poruku koja se prikazuje korisniku. Novo ogranicenje = nova klasa (OCP).
/// </summary>
public interface IPraviloDatoteke
{
    string? Provjeri(PredlozenaDatoteka datoteka);
}
