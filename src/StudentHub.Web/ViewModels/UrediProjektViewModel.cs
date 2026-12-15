using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace StudentHub.Web.ViewModels;

/// <summary>Obrazac za uredivanje postojeceg projekta (TIM4-55, TIM4-62).</summary>
public class UrediProjektViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Naziv projekta ne smije biti prazan.")]
    [StringLength(150, ErrorMessage = "Naziv smije imati najviše 150 znakova.")]
    [Display(Name = "Naziv projekta")]
    public string Naziv { get; set; } = "";

    [Required(ErrorMessage = "Opis projekta ne smije biti prazan.")]
    [StringLength(2000, ErrorMessage = "Opis smije imati najviše 2000 znakova.")]
    [Display(Name = "Opis projekta")]
    public string Opis { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Odaberite kategoriju projekta.")]
    [Display(Name = "Kategorija")]
    public int KategorijaId { get; set; }

    public bool JeObjavljen { get; set; }
    public DateTime? DatumZadnjeIzmjene { get; set; }

    public IEnumerable<SelectListItem> Kategorije { get; set; } = [];
}
