namespace StudentHub.Web.Services.Vjestine;

/// <summary>
/// Kriterij TIM4-59: korisnik bira iz jedinstvene liste. Odabir koji sadrzi nesto sto nije u listi
/// (izmijenjen zahtjev, vjestina obrisana u medjuvremenu) odbija se prije nego dotakne bazu.
/// Listu cita preko IKatalogVjestina, pa pravilo ne zna kako je lista pohranjena (DIP).
/// </summary>
public class SveVjestineMorajuPostojati : IPraviloOdabiraVjestina
{
    private readonly IKatalogVjestina _katalog;

    public SveVjestineMorajuPostojati(IKatalogVjestina katalog) => _katalog = katalog;

    public async Task<string?> ProvjeriAsync(OdabirVjestina odabir)
    {
        var poznate = (await _katalog.SveAsync()).Select(v => v.Id).ToHashSet();

        return odabir.VjestinaIds.All(poznate.Contains)
            ? null
            : "Odabrana je vještina koje nema na popisu. Osvježi stranicu i pokušaj ponovno.";
    }
}
