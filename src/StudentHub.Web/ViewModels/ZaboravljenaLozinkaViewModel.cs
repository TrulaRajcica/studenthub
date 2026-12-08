using System.ComponentModel.DataAnnotations;

namespace StudentHub.Web.ViewModels;

/// <summary>Obrazac za zahtjev obnove lozinke (TIM4-192): samo e-mail adresa racuna.</summary>
public class ZaboravljenaLozinkaViewModel
{
    [Display(Name = "E-mail adresa")]
    [Required(ErrorMessage = "Unesite e-mail adresu.")]
    [EmailAddress(ErrorMessage = "Unesite ispravnu e-mail adresu.")]
    [StringLength(255, ErrorMessage = "E-mail adresa može imati najviše {1} znakova.")]
    public string Email { get; set; } = "";
}
