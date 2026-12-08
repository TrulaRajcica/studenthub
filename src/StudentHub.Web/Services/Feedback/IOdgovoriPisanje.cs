namespace StudentHub.Web.Services.Feedback;

/// <summary>
/// Objava i brisanje odgovora na feedback (TIM4-46).
/// Odvojeno od IFeedbackPisanje (ISP): odgovori imaju svoja pravila i svoju obavijest,
/// a kontroler koji samo objavljuje komentar ne treba nijednu od ovih metoda.
/// </summary>
public interface IOdgovoriPisanje
{
    Task<RezultatFeedbacka> ObjaviAsync(NoviOdgovor podaci, int autorId);

    /// <summary>Soft delete vlastitog odgovora.</summary>
    Task<RezultatFeedbacka> ObrisiAsync(int odgovorId, int autorId);
}

/// <summary>Podaci za novi odgovor, neovisni o obrascu i o bazi.</summary>
public record NoviOdgovor(int FeedbackId, string Tekst);
