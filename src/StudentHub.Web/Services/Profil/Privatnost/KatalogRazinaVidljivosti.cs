using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Profil.Privatnost;

/// <summary>Razina vidljivosti onako kako je korisnik vidi na obrascu: naziv i objasnjenje.</summary>
public record OpisRazine(RazinaVidljivosti Razina, string Naziv, string Opis);

/// <summary>
/// Popis razina vidljivosti i njihove zadane vrijednosti. Cita se na vise mjesta (obrazac privatnosti,
/// provjera spremanja, odabir strategije), pa postoji tocno jedna dijeljena instanca.
/// </summary>
public interface IKatalogRazinaVidljivosti
{
    /// <summary>Sve razine, od najotvorenije do najzatvorenije.</summary>
    IReadOnlyList<OpisRazine> Razine { get; }

    OpisRazine Opis(RazinaVidljivosti razina);

    /// <summary>Je li vrijednost jedna od razina iz kataloga (obrana od brojke poslane izvana).</summary>
    bool JePoznata(RazinaVidljivosti razina);

    /// <summary>Zadana razina novog korisnika za dio profila.</summary>
    RazinaVidljivosti Zadano(DioProfila dio);
}

/// <summary>
/// Kreacijski obrazac Singleton (TIM4-138). Registrira se kao AddSingleton u Program.cs, pa DI
/// spremnik cijelo vrijeme aplikacije dijeli jednu instancu. Stanje se postavlja u konstruktoru
/// i poslije se nikad ne mijenja, pa je dijeljenje izmedu zahtjeva (niti) sigurno bez zakljucavanja.
/// Zasto DI singleton, a ne staticka Instance: klijenti ovise o sucelju pa se u testu
/// mogu zamijeniti, a zivotni ciklus vodi spremnik.
/// </summary>
public sealed class KatalogRazinaVidljivosti : IKatalogRazinaVidljivosti
{
    private readonly IReadOnlyDictionary<RazinaVidljivosti, OpisRazine> _poRazini;
    private readonly IReadOnlyDictionary<DioProfila, RazinaVidljivosti> _zadano;

    public KatalogRazinaVidljivosti()
    {
        Razine =
        [
            new(RazinaVidljivosti.Javno, "Javno", "Vide svi, i posjetitelji koji nisu prijavljeni."),
            new(RazinaVidljivosti.SamoPrijavljeni, "Samo prijavljeni", "Vide samo prijavljeni korisnici."),
            new(RazinaVidljivosti.SamoSuradnici, "Samo suradnici", "Vide samo korisnici s kojima dijelite projekt."),
            new(RazinaVidljivosti.Privatno, "Privatno", "Vidite samo vi.")
        ];

        _poRazini = Razine.ToDictionary(o => o.Razina);

        _zadano = new Dictionary<DioProfila, RazinaVidljivosti>
        {
            [DioProfila.Profil] = RazinaVidljivosti.Javno,
            [DioProfila.Email] = RazinaVidljivosti.SamoPrijavljeni,
            [DioProfila.Vjestine] = RazinaVidljivosti.Javno,
            [DioProfila.Projekti] = RazinaVidljivosti.Javno
        };
    }

    public IReadOnlyList<OpisRazine> Razine { get; }

    public OpisRazine Opis(RazinaVidljivosti razina) =>
        _poRazini.TryGetValue(razina, out var opis)
            ? opis
            : throw new ArgumentOutOfRangeException(nameof(razina), razina, "Nepoznata razina vidljivosti.");

    public bool JePoznata(RazinaVidljivosti razina) => _poRazini.ContainsKey(razina);

    public RazinaVidljivosti Zadano(DioProfila dio) =>
        _zadano.TryGetValue(dio, out var razina)
            ? razina
            : throw new ArgumentOutOfRangeException(nameof(dio), dio, null);
}
