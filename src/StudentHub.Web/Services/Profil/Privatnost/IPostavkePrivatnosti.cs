namespace StudentHub.Web.Services.Profil.Privatnost;

/// <summary>Citanje i spremanje postavki vidljivosti vlastitog profila (TIM4-152).</summary>
public interface IPostavkePrivatnosti
{
    Task<PostavkeVidljivosti?> DohvatiAsync(int korisnikId);
    Task<RezultatProfila> SpremiAsync(int korisnikId, PostavkeVidljivosti postavke);
}
