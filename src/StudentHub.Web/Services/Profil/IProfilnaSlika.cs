namespace StudentHub.Web.Services.Profil;

/// <summary>
/// Upload i uklanjanje profilne slike (TIM4-71). Odvojeno sucelje od uredivanja podataka (ISP):
/// kontroler koji samo prima sliku ne mora ovisiti o operacijama nad imenom i biografijom.
/// </summary>
public interface IProfilnaSlika
{
    /// <summary>Validira i sprema novu sliku; staru (ako postoji) brise tek nakon uspjesnog spremanja.</summary>
    Task<RezultatProfila> PostaviAsync(int korisnikId, Stream sadrzaj, string naziv);

    Task<RezultatProfila> UkloniAsync(int korisnikId);
}
