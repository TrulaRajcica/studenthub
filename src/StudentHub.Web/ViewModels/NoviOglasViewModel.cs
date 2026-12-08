using System.ComponentModel.DataAnnotations;
using StudentHub.Web.Services.Vjestine;

namespace StudentHub.Web.ViewModels;

/// <summary>Podaci obrasca za objavu oglasa za suradnika (TIM4-52, TIM4-54, TIM4-64).</summary>
public class NoviOglasViewModel
{
    public int ProjektId { get; set; }
    public string ProjektNaziv { get; set; } = "";

    [Display(Name = "Naziv uloge")]
    [Required(ErrorMessage = "Naziv uloge ne smije biti prazan.")]
    [StringLength(100, ErrorMessage = "Naziv uloge smije imati najviše {1} znakova.")]
    public string NazivUloge { get; set; } = "";

    [Display(Name = "Opis uloge")]
    [Required(ErrorMessage = "Opis uloge ne smije biti prazan.")]
    [StringLength(2000, ErrorMessage = "Opis smije imati najviše {1} znakova.")]
    public string Opis { get; set; } = "";

    [Display(Name = "Broj mjesta")]
    [Range(1, 20, ErrorMessage = "Broj mjesta mora biti između {1} i {2}.")]
    public int BrojMjesta { get; set; } = 1;

    [Display(Name = "Tražene vještine")]
    public List<int> VjestinaIds { get; set; } = new();

    /// <summary>Zajednicka lista vjestina za prikaz u obrascu; ne dolazi s klijenta.</summary>
    public IReadOnlyList<VjestinaStavka> SveVjestine { get; set; } = Array.Empty<VjestinaStavka>();
}
