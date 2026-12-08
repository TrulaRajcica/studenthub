using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Feedback.Pravila;

/// <summary>Vlastiti odgovor brise samo njegov autor, isto kao kod komentara (TIM4-144).</summary>
public class SamoAutorBriseOdgovor : IPraviloBrisanjaOdgovora
{
    public Task<string?> ProvjeriAsync(Models.OdgovorNaFeedback odgovor, int korisnikId, StudentHubDbContext db) =>
        Task.FromResult<string?>(odgovor.AutorId == korisnikId
            ? null
            : "Možeš obrisati samo vlastiti odgovor.");
}

/// <summary>Vec obrisan odgovor se ne brise drugi put.</summary>
public class ObrisanOdgovorSeViseNeDira : IPraviloBrisanjaOdgovora
{
    public Task<string?> ProvjeriAsync(Models.OdgovorNaFeedback odgovor, int korisnikId, StudentHubDbContext db) =>
        Task.FromResult<string?>(odgovor.JeObrisan ? "Ovaj odgovor je već obrisan." : null);
}
