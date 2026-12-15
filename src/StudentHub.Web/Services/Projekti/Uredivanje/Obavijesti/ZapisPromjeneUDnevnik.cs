namespace StudentHub.Web.Services.Projekti.Uredivanje.Obavijesti;

/// <summary>
/// Revizijski trag: tko je, kada i koja polja projekta promijenio.
/// Prvi pretplatnik na promjenu projekta; priprema za nadzor platforme (TIM4-86).
/// </summary>
public class ZapisPromjeneUDnevnik : IPretplatnikNaPromjenuProjekta
{
    private readonly ILogger<ZapisPromjeneUDnevnik> _log;

    public ZapisPromjeneUDnevnik(ILogger<ZapisPromjeneUDnevnik> log) => _log = log;

    public Task ObavijestiAsync(PromjenaProjekta promjena)
    {
        _log.LogInformation(
            "Projekt {ProjektId}: korisnik {KorisnikId} promijenio {Polja} u {Trenutak}.",
            promjena.ProjektId,
            promjena.VlasnikId,
            string.Join(", ", promjena.PromijenjenaPolja),
            promjena.Trenutak);

        return Task.CompletedTask;
    }
}
