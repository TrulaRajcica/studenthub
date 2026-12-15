namespace StudentHub.Web.Services.Suradnja.Ponude.Obavijesti;

/// <summary>
/// Drugi podrazred: isti tijek i isti tekst, samo drugi kanal. Postoji da se vidi
/// da zamjena kanala ne trazi nijednu izmjenu u <see cref="ObavjestavacVlasnika"/>.
/// </summary>
public class DnevnikObavjestavacVlasnika : ObavjestavacVlasnika
{
    private readonly ILogger<DnevnikKanal> _logKanala;

    public DnevnikObavjestavacVlasnika(ILogger<DnevnikObavjestavacVlasnika> log,
                                       ILogger<DnevnikKanal> logKanala) : base(log) =>
        _logKanala = logKanala;

    protected override IKanalObavijesti KreirajKanal() => new DnevnikKanal(_logKanala);
}
