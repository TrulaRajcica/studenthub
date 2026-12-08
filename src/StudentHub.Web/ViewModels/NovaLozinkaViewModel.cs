using System.ComponentModel.DataAnnotations;

namespace StudentHub.Web.ViewModels;

/// <summary>
/// Obrazac za postavljanje nove lozinke (TIM4-192). Jacinu lozinke ne provjeravaju atributi nego servis,
/// preko istih pravila kao pri registraciji (IProvjeraLozinke), pa se pravila ne dupliciraju.
/// Token nije oznacen kao obavezan: nedostajuci ili neispravan token servis tretira kao nevaljanu poveznicu.
/// </summary>
public class NovaLozinkaViewModel
{
    public string Token { get; set; } = "";

    [Display(Name = "Nova lozinka")]
    [DataType(DataType.Password)]
    [Required(ErrorMessage = "Unesite novu lozinku.")]
    public string Lozinka { get; set; } = "";

    [Display(Name = "Ponovi novu lozinku")]
    [DataType(DataType.Password)]
    [Required(ErrorMessage = "Ponovite novu lozinku.")]
    [Compare(nameof(Lozinka), ErrorMessage = "Lozinke se ne podudaraju.")]
    public string PotvrdaLozinke { get; set; } = "";
}
