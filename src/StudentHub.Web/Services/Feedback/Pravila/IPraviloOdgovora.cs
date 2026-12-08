using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Feedback.Pravila;

/// <summary>
/// Jedno pravilo pri objavi odgovora na feedback (TIM4-46).
/// Novo pravilo = nova klasa + jedan redak u Program.cs (OCP); sva pravila postuju
/// isti ugovor - poruka ili null, bez iznimki (LSP).
/// </summary>
public interface IPraviloOdgovora
{
    Task<string?> ProvjeriAsync(NoviOdgovor podaci, int autorId, StudentHubDbContext db);
}

/// <summary>Pravilo pri brisanju postojeceg odgovora. Zasebno jer gleda vec spremljeni zapis (ISP).</summary>
public interface IPraviloBrisanjaOdgovora
{
    Task<string?> ProvjeriAsync(Models.OdgovorNaFeedback odgovor, int korisnikId, StudentHubDbContext db);
}
