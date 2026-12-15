using StudentHub.Web.Data;
using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Suradnja.Ponude.Pravila;

/// <summary>
/// Jedno pravilo pri slanju ponude na oglas (TIM4-68, TIM4-76).
///
/// Odvojeno od pravila povlacenja (ISP): pri slanju se gleda oglas na koji se tek ide,
/// a pri povlacenju postojeca ponuda. Spojeno u jedno sucelje, pola bi pravila
/// dobivalo podatke koji im ne trebaju.
///
/// Ugovor koji vrijedi za sva pravila (LSP): vrati poruku za korisnika ili null,
/// nikad iznimku, i nista ne mijenja u bazi.
///
/// Oglas koji stize uvijek ima ucitan <see cref="Oglas.Projekt"/> - to jamci
/// <see cref="SlanjePonude"/>. Pravilo koje bi trazilo vise od toga krsilo bi ovaj ugovor.
/// </summary>
public interface IPraviloSlanja
{
    /// <summary>Naziv polja obrasca na koje se greska odnosi, ili prazno za sazetak iznad obrasca.</summary>
    string Polje { get; }

    Task<string?> ProvjeriAsync(Oglas oglas, int kandidatId, string poruka, StudentHubDbContext db);
}
