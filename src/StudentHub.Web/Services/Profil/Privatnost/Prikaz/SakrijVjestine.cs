namespace StudentHub.Web.Services.Profil.Privatnost.Prikaz;

public class SakrijVjestine : PrikazProfilaDekorator
{
    public SakrijVjestine(IPrikazProfila unutarnji) : base(unutarnji) { }

    public override IReadOnlyList<string> Vjestine => Array.Empty<string>();
    public override IReadOnlySet<DioProfila> SkriveniDijelovi => SkriveniUz(DioProfila.Vjestine);
}
