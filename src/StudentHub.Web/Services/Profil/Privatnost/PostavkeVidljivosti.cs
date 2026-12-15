using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Profil.Privatnost;

/// <summary>Razina vidljivosti za svaki dio profila. Ovo korisnik mijenja na stranici Privatnost.</summary>
public record PostavkeVidljivosti(
    RazinaVidljivosti Profil,
    RazinaVidljivosti Email,
    RazinaVidljivosti Vjestine,
    RazinaVidljivosti Projekti)
{
    public RazinaVidljivosti Razina(DioProfila dio) => dio switch
    {
        DioProfila.Profil => Profil,
        DioProfila.Email => Email,
        DioProfila.Vjestine => Vjestine,
        DioProfila.Projekti => Projekti,
        _ => throw new ArgumentOutOfRangeException(nameof(dio), dio, null)
    };
}
