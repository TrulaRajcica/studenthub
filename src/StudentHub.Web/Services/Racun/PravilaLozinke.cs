using System.Text;

namespace StudentHub.Web.Services.Racun;

/// <summary>Lozinka ima najmanje 8 znakova.</summary>
public class NajmanjeOsamZnakova : IPraviloLozinke
{
    public const int Granica = 8;

    public string? Provjeri(string lozinka) =>
        lozinka.Length >= Granica ? null : $"Lozinka mora imati najmanje {Granica} znakova.";
}

/// <summary>Lozinka sadrzi barem jedan broj.</summary>
public class BarJedanBroj : IPraviloLozinke
{
    public string? Provjeri(string lozinka) =>
        lozinka.Any(char.IsDigit) ? null : "Lozinka mora sadržavati barem jedan broj.";
}

/// <summary>Lozinka sadrzi barem jedno veliko slovo (uklj. č, ć, ž, š, đ).</summary>
public class BarJednoVelikoSlovo : IPraviloLozinke
{
    public string? Provjeri(string lozinka) =>
        lozinka.Any(char.IsUpper) ? null : "Lozinka mora sadržavati barem jedno veliko slovo.";
}

/// <summary>
/// bcrypt cita samo prvih 72 BAJTA lozinke, a znakovi poput č ili š u UTF-8 zauzimaju 2 bajta.
/// Bez ovog pravila bi se dulja lozinka tiho skratila, pa bi i drukciji kraj lozinke prolazio.
/// </summary>
public class NajviseSedamdesetDvaBajta : IPraviloLozinke
{
    public const int Granica = 72;

    public string? Provjeri(string lozinka) =>
        Encoding.UTF8.GetByteCount(lozinka) <= Granica
            ? null
            : "Lozinka je predugačka (znakovi poput č, š, ž zauzimaju više mjesta). Skrati je.";
}

/// <summary>Pokrece sva registrirana pravila i skuplja poruke onih koja nisu zadovoljena.</summary>
public class ProvjeraLozinke : IProvjeraLozinke
{
    private readonly IEnumerable<IPraviloLozinke> _pravila;

    public ProvjeraLozinke(IEnumerable<IPraviloLozinke> pravila) => _pravila = pravila;

    public IReadOnlyList<string> Provjeri(string lozinka) =>
        _pravila.Select(p => p.Provjeri(lozinka)).OfType<string>().ToList();
}
