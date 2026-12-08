namespace StudentHub.Web.Services.Racun;

/// <summary>
/// Umjesto slanja zapisuje poruku u log. Koristi se kad SMTP nije podešen (lokalni razvoj, demo na besplatnom
/// planu): poveznica za obnovu lozinke se tada pročita iz loga. Nikad ne baca iznimku, pa ispunjava isti
/// ugovor kao SMTP implementacija (LSP).
/// </summary>
public class DnevnikEmailPosiljatelj : IEmailPosiljatelj
{
    private readonly ILogger<DnevnikEmailPosiljatelj> _log;

    public DnevnikEmailPosiljatelj(ILogger<DnevnikEmailPosiljatelj> log) => _log = log;

    public Task PosaljiAsync(PorukaEmaila poruka)
    {
        _log.LogWarning(
            "SMTP nije podešen, e-mail se NE šalje nego se samo zapisuje.\nPrimatelj: {Primatelj}\nPredmet: {Predmet}\n{Tijelo}",
            poruka.Primatelj, poruka.Predmet, poruka.Tijelo);
        return Task.CompletedTask;
    }
}
