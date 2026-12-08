namespace StudentHub.Web.Services.Oglasi;

/// <summary>Objava oglasa za suradnika (TIM4-52). Odvojeno od citanja (ISP).</summary>
public interface IOglasiPisanje
{
    Task<RezultatOglasa> ObjaviAsync(NoviOglas podaci, int vlasnikId);
}

/// <summary>
/// Podaci za novi oglas, neovisni o obrascu i o bazi.
/// Broj slobodnih mjesta se ne unosi - kriterij prihvacanja kaze da je inicijalno
/// jednak broju mjesta, pa ga postavlja servis.
/// </summary>
public record NoviOglas(int ProjektId, string NazivUloge, string Opis, int BrojMjesta, IReadOnlyList<int> VjestinaIds);
