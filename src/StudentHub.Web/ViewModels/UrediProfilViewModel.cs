using System.ComponentModel.DataAnnotations;
using StudentHub.Web.Services.Profil;

namespace StudentHub.Web.ViewModels;

/// <summary>
/// Podaci s obrasca za uredivanje profila. Namjerno samo ime, prezime i biografija:
/// e-mail i uloga se ne mogu poslati kroz ovaj obrazac. Email i ProfilnaSlikaUrl
/// postoje samo za prikaz i kontroler ih puni iz baze, nikad iz zahtjeva.
/// </summary>
public class UrediProfilViewModel
{
    [Display(Name = "Ime")]
    [Required(ErrorMessage = "Unesite ime.")]
    [StringLength(ProfilGranice.Ime, ErrorMessage = "Ime može imati najviše {1} znakova.")]
    public string Ime { get; set; } = "";

    [Display(Name = "Prezime")]
    [Required(ErrorMessage = "Unesite prezime.")]
    [StringLength(ProfilGranice.Prezime, ErrorMessage = "Prezime može imati najviše {1} znakova.")]
    public string Prezime { get; set; } = "";

    [Display(Name = "O meni")]
    [StringLength(ProfilGranice.Biografija, ErrorMessage = "Biografija može imati najviše {1} znakova.")]
    public string? Biografija { get; set; }

    // --- samo za prikaz ---
    public string Email { get; set; } = "";
    public string? ProfilnaSlikaUrl { get; set; }
}
