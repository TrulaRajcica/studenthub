using StudentHub.Web.Services.Profil.Privatnost.Prikaz;

namespace StudentHub.Web.Services.Profil.Privatnost;

public enum StatusPregleda
{
    Ok,
    NijePronadjen,
    /// <summary>Profil vide samo prijavljeni, a gledatelj nije prijavljen: treba ga poslati na prijavu.</summary>
    ZahtijevaPrijavu,
    /// <summary>Gledatelju profil nije dostupan. Pogled to prikazuje kao da profila nema.</summary>
    Nedostupan
}

public record RezultatPregleda(StatusPregleda Status, IPrikazProfila? Prikaz)
{
    public static RezultatPregleda Bez(StatusPregleda status) => new(status, null);
}

/// <summary>Profil nekog korisnika onako kako ga vidi gledatelj (TIM4-153).</summary>
public interface IPregledProfila
{
    Task<RezultatPregleda> PregledajAsync(int profilId, int? gledateljId);
}

/// <summary>Trazenje korisnika po imenu; u rezultatima su samo profili koje gledatelj smije vidjeti (TIM4-153).</summary>
public interface IPretragaKorisnika
{
    Task<IReadOnlyList<IPrikazProfila>> TraziAsync(string? upit, int? gledateljId);
}
