using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Projekti.Materijali;

public record RezultatMaterijala(bool Uspjeh, string? Greska)
{
    public static readonly RezultatMaterijala Ok = new(true, null);
    public static RezultatMaterijala Problem(string poruka) => new(false, poruka);
}

/// <summary>
/// Materijali jednog projekta. Odvojeno sucelje od IProjektCitanje/IProjektPisanje
/// da ovisnik ne vuce na sebe operacije koje ne koristi (ISP).
/// </summary>
public interface IMaterijaliProjekta
{
    /// <summary>Projekt s ucitanim materijalima, ali samo ako je trazitelj njegov vlasnik.</summary>
    Task<Projekt?> DohvatiZaVlasnikaAsync(int projektId, int vlasnikId);

    Task<RezultatMaterijala> DodajDatotekuAsync(int projektId, int vlasnikId, Stream sadrzaj, string naziv, long velicina);

    Task<RezultatMaterijala> DodajPoveznicuAsync(int projektId, int vlasnikId, string poveznica, string? opis);

    /// <summary>
    /// Zamjena postojece datoteke novom (TIM4-55, TIM4-75): stara datoteka se brise iz
    /// pohrane, a zapis zadrzava svoje mjesto u redoslijedu. Poveznica se ne zamjenjuje.
    /// </summary>
    Task<RezultatMaterijala> ZamijeniDatotekuAsync(int materijalId, int vlasnikId,
                                                   Stream sadrzaj, string naziv, long velicina);

    Task<RezultatMaterijala> ObrisiAsync(int materijalId, int vlasnikId);
}
