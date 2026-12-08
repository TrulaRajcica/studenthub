namespace StudentHub.Web.Services.Vjestine;

/// <summary>Jedna vjestina iz zajednicke liste: samo ono sto treba za prikaz i odabir.</summary>
public record VjestinaStavka(int Id, string Naziv);

/// <summary>
/// Jedinstvena lista vjestina (kriterij TIM4-59: "ista lista sluzi za profil i za oglase").
/// Zato je to zasebno, usko sucelje: profil, oglasi (TIM4-52) i pravila odabira ovise samo o njemu,
/// nitko od njih ne mora znati kako se lista cuva (ISP, DIP).
/// </summary>
public interface IKatalogVjestina
{
    /// <summary>Sve vjestine, abecednim redom.</summary>
    Task<IReadOnlyList<VjestinaStavka>> SveAsync();
}
