namespace StudentHub.Web.Services.Profil.Privatnost.Prikaz;

public class SakrijEmail : PrikazProfilaDekorator
{
    public SakrijEmail(IPrikazProfila unutarnji) : base(unutarnji) { }

    public override string? Email => null;
    public override IReadOnlySet<DioProfila> SkriveniDijelovi => SkriveniUz(DioProfila.Email);
}
