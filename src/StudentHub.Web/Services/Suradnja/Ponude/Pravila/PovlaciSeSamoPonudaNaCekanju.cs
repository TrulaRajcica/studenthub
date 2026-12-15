using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Suradnja.Ponude.Pravila;

/// <summary>
/// Vec rijesena ponuda se ne povlaci. Bez ovoga bi dvostruki klik na Povuci
/// drugi put poslao vlasniku obavijest o povlacenju ponude koja je vec povucena.
/// </summary>
public class PovlaciSeSamoPonudaNaCekanju : IPraviloPovlacenja
{
    public Task<string?> ProvjeriAsync(Ponuda ponuda, int kandidatId) =>
        Task.FromResult<string?>(ponuda.Status == StatusPonude.NaCekanju
            ? null
            : "Ova ponuda više nije na čekanju, pa se ne može povući.");
}
