using System.ComponentModel.DataAnnotations;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Profil.Privatnost;

namespace StudentHub.Web.ViewModels;

/// <summary>
/// Obrazac postavki privatnosti. Razine koje se nude dolaze iz kataloga, ne iz pogleda,
/// pa nova razina ne zahtijeva izmjenu obrasca.
/// </summary>
public class PrivatnostViewModel
{
    [Display(Name = "Tko smije otvoriti moj profil")]
    public RazinaVidljivosti Profil { get; set; }

    [Display(Name = "E-mail adresa")]
    public RazinaVidljivosti Email { get; set; }

    [Display(Name = "Vještine")]
    public RazinaVidljivosti Vjestine { get; set; }

    [Display(Name = "Projekti")]
    public RazinaVidljivosti Projekti { get; set; }

    // --- samo za prikaz ---
    public IReadOnlyList<OpisRazine> Razine { get; set; } = Array.Empty<OpisRazine>();

    public static PrivatnostViewModel Iz(PostavkeVidljivosti p, IReadOnlyList<OpisRazine> razine) => new()
    {
        Profil = p.Profil, Email = p.Email, Vjestine = p.Vjestine, Projekti = p.Projekti, Razine = razine
    };

    public PostavkeVidljivosti UPostavke() => new(Profil, Email, Vjestine, Projekti);
}
