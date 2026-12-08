using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Feedback.Pravila;

/// <summary>Odgovor ne smije biti prazan ni duzi od 2000 znakova.</summary>
public class TekstOdgovoraJeObavezan : IPraviloOdgovora
{
    public const int NajviseZnakova = 2000;

    public Task<string?> ProvjeriAsync(NoviOdgovor p, int autorId, StudentHubDbContext db) =>
        Task.FromResult(Provjeri(p.Tekst));

    public static string? Provjeri(string? tekst)
    {
        var t = (tekst ?? "").Trim();
        if (t.Length == 0) return "Odgovor ne smije biti prazan.";
        if (t.Length > NajviseZnakova) return $"Odgovor smije imati najviše {NajviseZnakova} znakova.";
        return null;
    }
}
