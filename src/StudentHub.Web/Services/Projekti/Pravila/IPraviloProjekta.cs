using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Projekti.Pravila;

/// <summary>
/// Jedno poslovno pravilo pri stvaranju projekta.
/// Novo pravilo se dodaje kao nova klasa i registrira u Program.cs - ProjektServis
/// se pritom ne mijenja (OCP). Sva pravila su medusobno zamjenjiva (LSP).
/// </summary>
public interface IPraviloProjekta
{
    /// <summary>Naziv polja obrasca na koje se greska odnosi.</summary>
    string Polje { get; }

    /// <summary>Vraca poruku o gresci, ili null ako je pravilo ispunjeno.</summary>
    Task<string?> ProvjeriAsync(NoviProjekt podaci, int vlasnikId, StudentHubDbContext db);
}
