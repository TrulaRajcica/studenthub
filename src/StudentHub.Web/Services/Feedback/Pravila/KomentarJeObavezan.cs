using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Feedback.Pravila;

/// <summary>Komentar ne smije biti prazan i ne smije prijeci 2000 znakova.</summary>
public class KomentarJeObavezan : IPraviloFeedbacka
{
    public const int NajviseZnakova = 2000;

    public Task<string?> ProvjeriAsync(NoviFeedback p, int autorId, StudentHubDbContext db) =>
        Task.FromResult(Provjeri(p.Komentar));

    /// <summary>Ista provjera koristi se i pri izmjeni, da se pravilo ne pise dvaput.</summary>
    public static string? Provjeri(string? komentar)
    {
        var tekst = (komentar ?? "").Trim();
        if (tekst.Length == 0) return "Komentar ne smije biti prazan.";
        if (tekst.Length > NajviseZnakova) return $"Komentar smije imati najviše {NajviseZnakova} znakova.";
        return null;
    }
}
