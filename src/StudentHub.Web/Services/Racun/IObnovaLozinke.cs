namespace StudentHub.Web.Services.Racun;

/// <summary>
/// Prvi korak obnove lozinke: korisnik trazi poveznicu (TIM4-150). Odvojeno od postavljanja nove lozinke
/// (<see cref="IPostavljanjeNoveLozinke"/>): jedan ovisnik trazi, drugi postavlja, nitko ne vuce cijelo (ISP).
/// </summary>
public interface IZahtjevZaObnovu
{
    /// <summary>
    /// Ako racun s tim e-mailom postoji, stvara jednokratni token i salje poveznicu. Odgovor je isti i kad racun
    /// ne postoji, da se ne moze doznati koji su e-mailovi registrirani. Greska se vraca samo ako slanje
    /// e-maila ne uspije (kriterij TIM4-188).
    /// </summary>
    /// <param name="email">E-mail s obrasca (normalizira se unutra).</param>
    /// <param name="izradiPoveznicu">Iz tokena gradi potpunu poveznicu; zna je kontroler jer on poznaje rute.</param>
    Task<RezultatRacuna> ZatraziAsync(string email, Func<string, string> izradiPoveznicu);
}

/// <summary>Drugi korak: provjera poveznice i postavljanje nove lozinke (TIM4-192).</summary>
public interface IPostavljanjeNoveLozinke
{
    /// <summary>Je li poveznica jos valjana (postoji, nije istekla, nije iskoristena).</summary>
    Task<bool> JeValjanaAsync(string? token);

    /// <summary>Postavlja novu lozinku i troši token. Pogreska u lozinci ne troši token.</summary>
    Task<RezultatRacuna> PostaviAsync(string? token, string novaLozinka);
}
