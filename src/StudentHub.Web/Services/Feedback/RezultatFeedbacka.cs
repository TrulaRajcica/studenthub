namespace StudentHub.Web.Services.Feedback;

/// <summary>Ishod operacije nad feedbackom: uspjeh ili poruka koja se prikazuje korisniku.</summary>
public record RezultatFeedbacka(bool Uspjeh, string? Greska)
{
    public static readonly RezultatFeedbacka Ok = new(true, null);
    public static RezultatFeedbacka Problem(string poruka) => new(false, poruka);
}
