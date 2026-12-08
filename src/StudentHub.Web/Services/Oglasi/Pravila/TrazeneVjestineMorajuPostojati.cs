using StudentHub.Web.Data;
using StudentHub.Web.Services.Vjestine;

namespace StudentHub.Web.Services.Oglasi.Pravila;

/// <summary>
/// Kriterij TIM4-52: trazene vjestine biraju se iz zajednicke liste.
///
/// Pravilo citanje liste trazi preko IKatalogVjestina (TIM4-59) - iste apstrakcije koju
/// koristi i profil korisnika. Tako lista ostaje na jednom mjestu, a ovo pravilo ne zna
/// ni gdje je pohranjena ni tko je jos koristi (DIP).
/// </summary>
public class TrazeneVjestineMorajuPostojati : IPraviloOglasa
{
    private readonly IKatalogVjestina _katalog;

    public TrazeneVjestineMorajuPostojati(IKatalogVjestina katalog) => _katalog = katalog;

    public string Polje => "VjestinaIds";

    public async Task<string?> ProvjeriAsync(NoviOglas p, int vlasnikId, StudentHubDbContext db)
    {
        if (p.VjestinaIds.Count == 0) return null;   // praznim odabirom bavi se drugo pravilo

        var poznate = (await _katalog.SveAsync()).Select(v => v.Id).ToHashSet();

        return p.VjestinaIds.All(poznate.Contains)
            ? null
            : "Odabrana je vještina koje nema na popisu. Osvježi stranicu i pokušaj ponovno.";
    }
}
