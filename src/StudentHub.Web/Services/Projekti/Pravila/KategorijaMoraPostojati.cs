using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Projekti.Pravila;

public class KategorijaMoraPostojati : IPraviloProjekta
{
    public string Polje => "KategorijaId";

    public async Task<string?> ProvjeriAsync(NoviProjekt p, int vlasnikId, StudentHubDbContext db)
    {
        if (p.KategorijaId <= 0)
            return "Odaberite kategoriju projekta.";

        var postoji = await db.Kategorije.AnyAsync(k => k.Id == p.KategorijaId);
        return postoji ? null : "Odabrana kategorija ne postoji.";
    }
}

/// <summary>
/// Isti vlasnik ne moze imati dva projekta istog naziva - sprjecava zabunu na profilu.
/// Primjer pravila dodanog bez ijedne izmjene ProjektServisa (OCP).
/// </summary>
public class NazivJeJedinstvenPoVlasniku : IPraviloProjekta
{
    public string Polje => "Naziv";

    public async Task<string?> ProvjeriAsync(NoviProjekt p, int vlasnikId, StudentHubDbContext db)
    {
        var naziv = (p.Naziv ?? "").Trim();
        if (naziv.Length == 0) return null;   // prazan naziv hvata NazivJeObavezan

        var vecPostoji = await db.Projekti
            .AnyAsync(x => x.VlasnikId == vlasnikId && !x.JeObrisan && x.Naziv == naziv);

        return vecPostoji ? "Već imaš projekt s ovim nazivom." : null;
    }
}
