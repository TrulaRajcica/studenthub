using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Profil.Privatnost.Strategije;

/// <summary>Bira strategiju prema razini umjesto lanca if/switch uvjeta.</summary>
public interface IProvjeraVidljivosti
{
    bool Smije(RazinaVidljivosti razina, KontekstGledanja kontekst);
}

public class ProvjeraVidljivosti : IProvjeraVidljivosti
{
    private readonly IReadOnlyDictionary<RazinaVidljivosti, IStrategijaVidljivosti> _strategije;

    public ProvjeraVidljivosti(IEnumerable<IStrategijaVidljivosti> strategije, IKatalogRazinaVidljivosti katalog)
    {
        _strategije = strategije.ToDictionary(s => s.Razina);

        // Razina bez strategije je greska konfiguracije: bolje da aplikacija padne pri prvom
        // pozivu nego da se tiho prikaze nesto sto je korisnik zatvorio.
        foreach (var opis in katalog.Razine)
            if (!_strategije.ContainsKey(opis.Razina))
                throw new InvalidOperationException(
                    $"Za razinu vidljivosti {opis.Razina} nije registrirana strategija (vidi Program.cs).");
    }

    public bool Smije(RazinaVidljivosti razina, KontekstGledanja kontekst) =>
        _strategije.TryGetValue(razina, out var strategija) && strategija.SmijeVidjeti(kontekst);
}
