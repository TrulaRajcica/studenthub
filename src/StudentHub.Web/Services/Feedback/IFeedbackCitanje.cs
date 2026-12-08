using StudentHub.Web.Models.ViewModels;

namespace StudentHub.Web.Services.Feedback;

/// <summary>
/// Citanje feedbacka za prikaz. Odvojeno od pisanja (ISP): ProjektiController samo prikazuje
/// stranicu projekta i ne treba mu nijedna metoda koja mijenja podatke.
/// </summary>
public interface IFeedbackCitanje
{
    /// <summary>Sve sto stranica projekta treba za prikaz feedbacka, ili null ako projekt ne postoji.</summary>
    Task<FeedbackProjektaVm?> DohvatiZaProjektAsync(int projektId, int? trenutniKorisnikId, int? filtarOcjena);

    /// <summary>Feedback koji korisnik smije urediti, ili null ako nije njegov ili je obrisan.</summary>
    Task<Models.Feedback?> DohvatiVlastitiAsync(int feedbackId, int autorId);
}
