namespace StudentHub.Web.Services.Feedback;

/// <summary>
/// Objava, izmjena i brisanje feedbacka. Odvojeno od citanja (ISP).
/// Vraca RezultatFeedbacka umjesto iznimke, da kontroler poruku moze prikazati uz obrazac.
/// </summary>
public interface IFeedbackPisanje
{
    Task<RezultatFeedbacka> ObjaviAsync(NoviFeedback podaci, int autorId);

    /// <summary>Izmjena vlastitog komentara i ocjene (TIM4-144).</summary>
    Task<RezultatFeedbacka> IzmijeniAsync(int feedbackId, int autorId, string komentar, int ocjena);

    /// <summary>Soft delete vlastitog komentara (TIM4-144).</summary>
    Task<RezultatFeedbacka> ObrisiAsync(int feedbackId, int autorId);
}

/// <summary>Podaci za novi feedback, neovisni o obrascu i o bazi.</summary>
public record NoviFeedback(int ProjektId, string Komentar, int Ocjena);
