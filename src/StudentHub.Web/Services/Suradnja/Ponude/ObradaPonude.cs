using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Suradnja.Ponude.Obavijesti;

namespace StudentHub.Web.Services.Suradnja.Ponude;

/// <summary>Ulaz u obradu. CiljId je oglas kod slanja, a postojeca ponuda kod povlacenja.</summary>
public record ZahtjevPonude(int CiljId, int KorisnikId, string Poruka = "");

/// <summary>
/// Ishod prvog koraka: ili greska za korisnika, ili sve sto sljedeci koraci trebaju.
/// Obavijest se slaze ovdje jer su tu ucitani projekt, vlasnik i kandidat.
/// </summary>
public record PripremaPonude(string? Polje, string? Greska, Ponuda? Ponuda, ObavijestVlasniku? Obavijest)
{
    public static PripremaPonude Problem(string polje, string greska) => new(polje, greska, null, null);
    public static PripremaPonude Spremno(Ponuda ponuda, ObavijestVlasniku obavijest) => new(null, null, ponuda, obavijest);
}

/// <summary>
/// Oblikovni obrazac: TEMPLATE METHOD (ponasajni).
///
/// Problem: slanje i povlacenje ponude su isti tijek - provjeri pravila, promijeni stanje
/// ponude, spremi, obavijesti vlasnika. Napisani kao dva zasebna servisa, taj bi tijek
/// postojao dvaput, pa bi se popravak u jednom lako zaboravio u drugom.
///
/// Rjesenje: redoslijed koraka stoji ovdje i samo ovdje, a podrazredi popunjavaju dva
/// koraka koja se stvarno razlikuju. <see cref="ObradiAsync"/> nije virtual, pa podrazred
/// smije promijeniti korake, ali ne i njihov redoslijed (u C#-u je dovoljno ne napisati
/// virtual; Java za isto treba final).
/// </summary>
public abstract class ObradaPonude
{
    protected readonly StudentHubDbContext Db;
    private readonly ObavjestavacVlasnika _obavjestavac;

    protected ObradaPonude(StudentHubDbContext db, ObavjestavacVlasnika obavjestavac)
    {
        Db = db;
        _obavjestavac = obavjestavac;
    }

    /// <summary>Kostur tijeka, jednak za slanje i za povlacenje.</summary>
    public async Task<RezultatPonude> ObradiAsync(ZahtjevPonude zahtjev)
    {
        // 1. korak se razlikuje: sto se ucitava i koja pravila vrijede
        var priprema = await PripremiAsync(zahtjev);
        if (priprema.Greska is not null)
            return RezultatPonude.Problem(priprema.Polje ?? "", priprema.Greska);

        var ponuda = priprema.Ponuda!;

        // 2. korak se razlikuje: nova ponuda ili promjena statusa postojece
        PrimijeniPromjenu(ponuda);

        // 3. i 4. korak su zajednicki za oba tijeka
        await Db.SaveChangesAsync();
        await _obavjestavac.ObavijestiAsync(priprema.Obavijest!);

        return RezultatPonude.Ok(ponuda.Id);
    }

    /// <summary>Ucitaj sto treba i provjeri pravila. Vraca gresku ili pripremljenu ponudu.</summary>
    protected abstract Task<PripremaPonude> PripremiAsync(ZahtjevPonude zahtjev);

    /// <summary>Upisi promjenu u objekt; spremanje radi kostur.</summary>
    protected abstract void PrimijeniPromjenu(Ponuda ponuda);
}
