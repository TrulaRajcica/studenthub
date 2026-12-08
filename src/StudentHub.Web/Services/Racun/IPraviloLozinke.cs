namespace StudentHub.Web.Services.Racun;

/// <summary>
/// Jedno pravilo jacine lozinke. Vraca null ako lozinka zadovoljava pravilo, inace poruku za korisnika.
/// Novo pravilo = nova klasa + jedan redak u Program.cs; registracija i obnova lozinke se ne mijenjaju (OCP).
/// </summary>
public interface IPraviloLozinke
{
    string? Provjeri(string lozinka);
}

/// <summary>
/// Sva pravila lozinke odjednom. Registracija i obnova lozinke koriste isti skup pravila,
/// pa se "sto je dobra lozinka" definira na jednom mjestu.
/// </summary>
public interface IProvjeraLozinke
{
    /// <summary>Poruke svih prekrsenih pravila; prazna lista znaci da je lozinka u redu.</summary>
    IReadOnlyList<string> Provjeri(string lozinka);
}
