using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Projekti.Uredivanje.Pravila;

/// <summary>
/// Jedno poslovno pravilo nad izmjenom postojeceg projekta.
/// Odvojeno od IPraviloProjekta jer se pravila unosa i pravila izmjene razlikuju:
/// pri izmjeni projekt vec postoji, pa se mora izuzeti iz provjera nad samim sobom.
///
/// Novo pravilo = nova klasa + jedan redak u Program.cs, fasada se ne mijenja (OCP).
/// Sva pravila vracaju null kad je sve u redu, inace poruku za korisnika (LSP).
/// </summary>
public interface IPraviloIzmjeneProjekta
{
    /// <summary>Naziv polja obrasca na koje se greska odnosi.</summary>
    string Polje { get; }

    Task<string?> ProvjeriAsync(IzmjenaProjekta izmjena, StudentHubDbContext db);
}
