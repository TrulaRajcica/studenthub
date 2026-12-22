using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace StudentHub.Tests;

/// <summary>
/// Zajednicka priprema kontrolera za jedinicne testove (TIM4-206).
///
/// Kontroler izvan cjevovoda nema ni HttpContext ni TempData, a nasi kontroleri preko
/// TempData javljaju poruke i greske. Ovdje se podmece najmanji moguci kontekst:
/// prazan DefaultHttpContext i TempData nad dummy pruzateljem, koji se nikad ne cita.
/// </summary>
internal static class KontroleriTestPomocnici
{
    public static T SKontekstom<T>(this T kontroler) where T : Controller
    {
        var kontekst = new DefaultHttpContext();

        kontroler.ControllerContext = new ControllerContext { HttpContext = kontekst };
        kontroler.TempData = new TempDataDictionary(kontekst, Mock.Of<ITempDataProvider>());

        return kontroler;
    }

    /// <summary>Poruka koju je kontroler ostavio u TempData, ili null.</summary>
    public static string? Poruka(this Controller kontroler) => kontroler.TempData["Poruka"] as string;

    /// <summary>Greska koju je kontroler ostavio u TempData, ili null.</summary>
    public static string? Greska(this Controller kontroler) => kontroler.TempData["Greska"] as string;
}
