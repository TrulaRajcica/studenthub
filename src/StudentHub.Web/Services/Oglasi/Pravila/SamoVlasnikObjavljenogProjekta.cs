using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Oglasi.Pravila;

/// <summary>
/// Kriterij TIM4-52: oglas moze objaviti samo vlasnik objavljenog projekta.
/// Skica i obrisan projekt ne primaju oglase - na njih se nitko ne moze ni javiti.
/// </summary>
public class SamoVlasnikObjavljenogProjekta : IPraviloOglasa
{
    public string Polje => "ProjektId";

    public async Task<string?> ProvjeriAsync(NoviOglas p, int vlasnikId, StudentHubDbContext db)
    {
        var projekt = await db.Projekti
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == p.ProjektId);

        if (projekt is null || projekt.JeObrisan) return "Projekt ne postoji.";
        if (projekt.VlasnikId != vlasnikId) return "Oglas za suradnika može objaviti samo vlasnik projekta.";
        if (!projekt.JeObjavljen) return "Projekt mora biti objavljen prije nego na njega objaviš oglas.";

        return null;
    }
}
