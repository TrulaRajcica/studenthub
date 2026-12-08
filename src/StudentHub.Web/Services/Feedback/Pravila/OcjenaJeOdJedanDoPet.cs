using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Feedback.Pravila;

/// <summary>Ocjena je cijeli broj od 1 do 5.</summary>
public class OcjenaJeOdJedanDoPet : IPraviloFeedbacka
{
    public Task<string?> ProvjeriAsync(NoviFeedback p, int autorId, StudentHubDbContext db) =>
        Task.FromResult(Provjeri(p.Ocjena));

    public static string? Provjeri(int ocjena) =>
        ocjena is < 1 or > 5 ? "Ocjena mora biti cijeli broj od 1 do 5." : null;
}
