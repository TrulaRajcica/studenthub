using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Suradnja.Ponude.Pravila;

/// <summary>
/// Kriterij prihvacanja TIM4-68 i podzadatak TIM4-76: najvise jedna AKTIVNA ponuda
/// po kandidatu na istom oglasu.
///
/// Povucena i odbijena ponuda nisu aktivne, pa se kandidat smije prijaviti ponovno.
/// Isto pravilo stoji i u bazi kao djelomican jedinstven indeks: ovdje zato da korisnik
/// dobije poruku, a u bazi zato da dva istovremena zahtjeva ne provuku dvije ponude.
/// </summary>
public class JednaAktivnaPonudaPoOglasu : IPraviloSlanja
{
    public string Polje => "";

    public async Task<string?> ProvjeriAsync(Oglas oglas, int kandidatId, string poruka, StudentHubDbContext db)
    {
        var vecPoslana = await db.Ponude.AnyAsync(p => p.OglasId == oglas.Id
                                                    && p.KandidatId == kandidatId
                                                    && p.Status == StatusPonude.NaCekanju);

        return vecPoslana ? "Već imaš poslanu ponudu na ovaj oglas." : null;
    }
}
