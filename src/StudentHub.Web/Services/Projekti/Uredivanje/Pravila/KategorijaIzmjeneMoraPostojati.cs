using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Projekti.Uredivanje.Pravila;

public class KategorijaIzmjeneMoraPostojati : IPraviloIzmjeneProjekta
{
    public string Polje => "KategorijaId";

    public async Task<string?> ProvjeriAsync(IzmjenaProjekta izmjena, StudentHubDbContext db)
    {
        if (izmjena.KategorijaId <= 0)
            return "Odaberite kategoriju projekta.";

        var postoji = await db.Kategorije.AnyAsync(k => k.Id == izmjena.KategorijaId);
        return postoji ? null : "Odabrana kategorija ne postoji.";
    }
}

/// <summary>
/// Isti vlasnik ni nakon izmjene ne smije imati dva projekta istog naziva.
/// Za razliku od pravila pri unosu, projekt koji se mijenja izuzima se iz provjere,
/// inace bi spremanje bez promjene naziva prijavilo gresku na samom sebi.
/// </summary>
public class NoviNazivOstajeJedinstven : IPraviloIzmjeneProjekta
{
    public string Polje => "Naziv";

    public async Task<string?> ProvjeriAsync(IzmjenaProjekta izmjena, StudentHubDbContext db)
    {
        var vecPostoji = await db.Projekti.AnyAsync(p => p.VlasnikId == izmjena.VlasnikId
                                                      && p.Id != izmjena.ProjektId
                                                      && !p.JeObrisan
                                                      && p.Naziv == izmjena.Naziv);

        return vecPostoji ? "Već imaš projekt s ovim nazivom." : null;
    }
}
