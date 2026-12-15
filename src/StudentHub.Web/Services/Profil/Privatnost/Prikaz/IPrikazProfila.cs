namespace StudentHub.Web.Services.Profil.Privatnost.Prikaz;

public record ProjektSazetak(int Id, string Naziv);

/// <summary>
/// Profil onako kako ga vidi odredeni gledatelj. Strukturni obrazac Decorator (TIM4-138) omata
/// ovo sucelje: svaki omotac sakriva jedan dio, a ostalo prosljeduje dalje.
/// </summary>
public interface IPrikazProfila
{
    int Id { get; }
    string Ime { get; }
    string Prezime { get; }
    string PunoIme { get; }
    string Inicijali { get; }
    string? ProfilnaSlikaUrl { get; }
    string? Biografija { get; }
    DateTime DatumRegistracije { get; }

    /// <summary>E-mail, ili null ako je skriven.</summary>
    string? Email { get; }

    IReadOnlyList<string> Vjestine { get; }
    IReadOnlyList<ProjektSazetak> Projekti { get; }

    /// <summary>Dijelovi koje je neki omotac sakrio; pogled po njima pokazuje poruku "privatno".</summary>
    IReadOnlySet<DioProfila> SkriveniDijelovi { get; }
}
