using System.ComponentModel.DataAnnotations;

namespace StudentHub.Web.ViewModels;

/// <summary>
/// Podaci s obrasca za prijavu. Za razliku od registracije ovdje se NE provjerava jacina lozinke:
/// obrazac samo trazi da polja nisu prazna, a je li lozinka tocna odlucuje hash u bazi.
/// </summary>
public class PrijavaViewModel
{
    [Display(Name = "E-mail adresa")]
    [Required(ErrorMessage = "Unesite e-mail adresu.")]
    [StringLength(255, ErrorMessage = "E-mail adresa može imati najviše {1} znakova.")]
    public string Email { get; set; } = "";

    [Display(Name = "Lozinka")]
    [DataType(DataType.Password)]
    [Required(ErrorMessage = "Unesite lozinku.")]
    public string Lozinka { get; set; } = "";

    /// <summary>Stranica na koju se korisnik vraca nakon prijave (ako je dosao sa zasticene stranice).</summary>
    public string? ReturnUrl { get; set; }
}
