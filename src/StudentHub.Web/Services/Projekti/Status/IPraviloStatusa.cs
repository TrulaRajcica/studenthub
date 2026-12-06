using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Projekti.Status;

/// <summary>Zahtjev za promjenu statusa, bez ovisnosti o web sloju.</summary>
public record PromjenaStatusa(Projekt Projekt, StatusProjekta Novi);

/// <summary>
/// Jedno pravilo nad promjenom statusa projekta. Vraca null ako je promjena dopustena,
/// inace poruku. Novo pravilo = nova klasa + jedna registracija (OCP).
/// </summary>
public interface IPraviloStatusa
{
    string? Provjeri(PromjenaStatusa promjena);
}
