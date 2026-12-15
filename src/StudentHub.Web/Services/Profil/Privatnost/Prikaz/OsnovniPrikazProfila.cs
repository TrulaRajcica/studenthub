namespace StudentHub.Web.Services.Profil.Privatnost.Prikaz;

/// <summary>Potpuni profil, bez ikakvog skrivanja. Omotaci se slazu oko ove klase.</summary>
public class OsnovniPrikazProfila : IPrikazProfila
{
    public OsnovniPrikazProfila(
        PodaciProfila podaci,
        IReadOnlyList<string> vjestine,
        IReadOnlyList<ProjektSazetak> projekti)
    {
        Id = podaci.Id;
        Ime = podaci.Ime;
        Prezime = podaci.Prezime;
        Email = podaci.Email;
        Biografija = podaci.Biografija;
        ProfilnaSlikaUrl = podaci.ProfilnaSlikaUrl;
        DatumRegistracije = podaci.DatumRegistracije;
        Inicijali = podaci.Inicijali;
        Vjestine = vjestine;
        Projekti = projekti;
    }

    public int Id { get; }
    public string Ime { get; }
    public string Prezime { get; }
    public string PunoIme => $"{Ime} {Prezime}";
    public string Inicijali { get; }
    public string? ProfilnaSlikaUrl { get; }
    public string? Biografija { get; }
    public DateTime DatumRegistracije { get; }
    public string? Email { get; }
    public IReadOnlyList<string> Vjestine { get; }
    public IReadOnlyList<ProjektSazetak> Projekti { get; }
    public IReadOnlySet<DioProfila> SkriveniDijelovi { get; } = new HashSet<DioProfila>();
}
