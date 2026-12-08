namespace StudentHub.Web.Services.Feedback;

/// <summary>
/// Izracun prosjecne ocjene i broja ocjena projekta.
///
/// Izdvojeno iz servisa feedbacka (SRP): objava, izmjena i brisanje komentara mijenjaju se
/// iz jednog razloga, a nacin na koji se prosjek racuna iz drugog. Servisi koji pisu feedback
/// ovise o ovom sucelju, ne o konkretnom izracunu (DIP).
/// </summary>
public interface IProsjekProjekta
{
    /// <summary>Ponovno izracunava i sprema prosjek i broj ocjena projekta.</summary>
    Task OsvjeziAsync(int projektId);
}
