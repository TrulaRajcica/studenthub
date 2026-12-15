using System.ComponentModel.DataAnnotations;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Suradnja.Ponude.Pravila;

namespace StudentHub.Web.ViewModels;

/// <summary>Jedan otvoren oglas u sekciji na stranici projekta (TIM4-68).</summary>
public record StavkaOglasa(Oglas Oglas, bool VecPoslanaPonuda);

/// <summary>Sekcija "Traže se suradnici" na stranici projekta.</summary>
public class OglasiZaSuradnjuVm
{
    public int ProjektId { get; set; }
    public bool KorisnikJePrijavljen { get; set; }
    public bool JeVlasnikProjekta { get; set; }
    public bool JeClanTima { get; set; }

    public IReadOnlyList<StavkaOglasa> Oglasi { get; set; } = [];

    /// <summary>Smije li korisnik poslati ponudu bas na ovaj oglas. Ista pravila vrijede i u servisu.</summary>
    public bool SmijePoslati(StavkaOglasa stavka) =>
        KorisnikJePrijavljen
        && !JeVlasnikProjekta
        && !JeClanTima
        && !stavka.VecPoslanaPonuda
        && stavka.Oglas.BrojSlobodnihMjesta > 0;

    /// <summary>Zasto obrazac nije prikazan, da korisnik ne gleda prazninu.</summary>
    public string? RazlogBezObrasca(StavkaOglasa stavka) =>
        !KorisnikJePrijavljen       ? "Za slanje ponude potrebno je prijaviti se."
        : JeVlasnikProjekta         ? "Ovo je tvoj projekt."
        : JeClanTima                ? "Već si član tima na ovom projektu."
        : stavka.VecPoslanaPonuda   ? "Ponuda je poslana i čeka odgovor."
        : stavka.Oglas.BrojSlobodnihMjesta <= 0 ? "Nema slobodnih mjesta."
        : null;
}

/// <summary>Obrazac za slanje ponude.</summary>
public class NovaPonudaViewModel
{
    public int OglasId { get; set; }
    public int ProjektId { get; set; }

    [Required(ErrorMessage = "Napiši popratnu poruku uz ponudu.")]
    [StringLength(PorukaJeObavezna.NajviseZnakova,
        ErrorMessage = "Poruka smije imati najviše {1} znakova.")]
    [Display(Name = "Popratna poruka")]
    public string Poruka { get; set; } = "";
}

/// <summary>Jedan redak na stranici "Moje ponude".</summary>
public class MojaPonudaVm
{
    public int PonudaId { get; set; }
    public int ProjektId { get; set; }
    public string NazivProjekta { get; set; } = "";
    public string NazivUloge { get; set; } = "";
    public string? Poruka { get; set; }
    public StatusPonude Status { get; set; }
    public DateTime DatumSlanja { get; set; }

    public bool SmijePovuci => Status == StatusPonude.NaCekanju;
}
