namespace StudentHub.Web.Services.Profil.Privatnost.Prikaz;

public class SakrijProjekte : PrikazProfilaDekorator
{
    public SakrijProjekte(IPrikazProfila unutarnji) : base(unutarnji) { }

    public override IReadOnlyList<ProjektSazetak> Projekti => Array.Empty<ProjektSazetak>();
    public override IReadOnlySet<DioProfila> SkriveniDijelovi => SkriveniUz(DioProfila.Projekti);
}
