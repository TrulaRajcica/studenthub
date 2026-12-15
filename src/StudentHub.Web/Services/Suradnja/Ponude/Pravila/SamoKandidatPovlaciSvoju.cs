using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Suradnja.Ponude.Pravila;

/// <summary>Kriterij prihvacanja TIM4-68: student povlaci VLASTITU ponudu. Ni vlasnik projekta ni administrator.</summary>
public class SamoKandidatPovlaciSvoju : IPraviloPovlacenja
{
    public Task<string?> ProvjeriAsync(Ponuda ponuda, int kandidatId) =>
        Task.FromResult<string?>(ponuda.KandidatId == kandidatId
            ? null
            : "Možeš povući samo vlastitu ponudu.");
}
