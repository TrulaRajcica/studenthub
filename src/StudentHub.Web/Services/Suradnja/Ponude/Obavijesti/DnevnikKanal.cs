namespace StudentHub.Web.Services.Suradnja.Ponude.Obavijesti;

/// <summary>
/// Drugi kanal: obavijest se samo zapise u dnevnik aplikacije. Koristi se u razvoju i u testu,
/// a postoji i zato da se vidi da <see cref="ObavjestavacVlasnika"/> doista ne ovisi o e-mailu.
/// </summary>
public class DnevnikKanal : IKanalObavijesti
{
    private readonly ILogger<DnevnikKanal> _log;

    public DnevnikKanal(ILogger<DnevnikKanal> log) => _log = log;

    public Task PosaljiAsync(PorukaKanala poruka)
    {
        _log.LogInformation("Obavijest za {Ime} <{Email}>: {Naslov}\n{Tekst}",
            poruka.PrimateljIme, poruka.PrimateljEmail, poruka.Naslov, poruka.Tekst);

        return Task.CompletedTask;
    }
}
