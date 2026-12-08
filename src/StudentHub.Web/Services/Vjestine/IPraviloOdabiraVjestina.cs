namespace StudentHub.Web.Services.Vjestine;

/// <summary>Odabir koji korisnik zeli spremiti, bez duplikata.</summary>
public record OdabirVjestina(int KorisnikId, IReadOnlySet<int> VjestinaIds);

/// <summary>
/// Jedno pravilo nad odabirom vjestina. Vraca null ako je odabir u redu, inace poruku za korisnika.
/// Novo pravilo = nova klasa + jedan redak u Program.cs, VjestineKorisnikaServis se ne mijenja (OCP).
/// </summary>
public interface IPraviloOdabiraVjestina
{
    Task<string?> ProvjeriAsync(OdabirVjestina odabir);
}
