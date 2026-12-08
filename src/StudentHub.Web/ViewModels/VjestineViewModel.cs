namespace StudentHub.Web.ViewModels;

/// <summary>Jedna vjestina na obrascu: naziv i je li je korisnik vec odabrao.</summary>
public record VjestinaOdabir(int Id, string Naziv, bool Odabrana);

/// <summary>Stranica "Moje vjestine": cijela zajednicka lista s oznacenim odabranima.</summary>
public class VjestineViewModel
{
    public IReadOnlyList<VjestinaOdabir> Stavke { get; set; } = [];

    /// <summary>Profil bez vjestina ne ulazi u preporuke suradnika (TIM4-59), pa se prikazuje upozorenje.</summary>
    public bool UlaziUPreporuke { get; set; }
}
