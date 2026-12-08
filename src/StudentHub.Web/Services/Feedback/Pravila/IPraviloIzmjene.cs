using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Feedback.Pravila;

/// <summary>
/// Jedno pravilo pri izmjeni ili brisanju postojeceg feedbacka (TIM4-144).
///
/// Zasebno od IPraviloFeedbacka jer su pitanja razlicita: pri objavi se provjerava sadrzaj i
/// pravo na objavu, a ovdje tko smije dirati vec postojeci zapis. Spajanjem u jedno sucelje
/// pravila bi dobila parametre koji im ne trebaju (ISP).
/// </summary>
public interface IPraviloIzmjene
{
    Task<string?> ProvjeriAsync(Models.Feedback feedback, int korisnikId, StudentHubDbContext db);
}
