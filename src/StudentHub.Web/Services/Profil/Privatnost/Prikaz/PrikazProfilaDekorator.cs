namespace StudentHub.Web.Services.Profil.Privatnost.Prikaz;

/// <summary>
/// Zajednicka baza omotaca: sve prosljeduje omotanom prikazu. Konkretni omotac nadjaca samo
/// ono sto skriva, pa ne ponavlja ostala svojstva.
/// </summary>
public abstract class PrikazProfilaDekorator : IPrikazProfila
{
    protected PrikazProfilaDekorator(IPrikazProfila unutarnji) => Unutarnji = unutarnji;

    protected IPrikazProfila Unutarnji { get; }

    public int Id => Unutarnji.Id;
    public string Ime => Unutarnji.Ime;
    public string Prezime => Unutarnji.Prezime;
    public string PunoIme => Unutarnji.PunoIme;
    public string Inicijali => Unutarnji.Inicijali;
    public string? ProfilnaSlikaUrl => Unutarnji.ProfilnaSlikaUrl;
    public string? Biografija => Unutarnji.Biografija;
    public DateTime DatumRegistracije => Unutarnji.DatumRegistracije;

    public virtual string? Email => Unutarnji.Email;
    public virtual IReadOnlyList<string> Vjestine => Unutarnji.Vjestine;
    public virtual IReadOnlyList<ProjektSazetak> Projekti => Unutarnji.Projekti;
    public virtual IReadOnlySet<DioProfila> SkriveniDijelovi => Unutarnji.SkriveniDijelovi;

    /// <summary>Skup skrivenih dijelova omotanog prikaza uz jedan novi dio.</summary>
    protected IReadOnlySet<DioProfila> SkriveniUz(DioProfila dio) =>
        new HashSet<DioProfila>(Unutarnji.SkriveniDijelovi) { dio };
}
