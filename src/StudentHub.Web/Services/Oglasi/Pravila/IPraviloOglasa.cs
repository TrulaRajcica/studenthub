using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Oglasi.Pravila;

/// <summary>
/// Jedno poslovno pravilo pri objavi oglasa.
///
/// Novo pravilo dodaje se kao nova klasa i jedan redak u Program.cs - servis se ne mijenja (OCP).
/// Sva pravila su medusobno zamjenjiva jer postuju isti ugovor: vrate poruku ili null,
/// ne bacaju iznimke i ne mijenjaju podatke (LSP).
/// </summary>
public interface IPraviloOglasa
{
    /// <summary>Naziv polja obrasca na koje se greska odnosi.</summary>
    string Polje { get; }

    Task<string?> ProvjeriAsync(NoviOglas podaci, int vlasnikId, StudentHubDbContext db);
}
