using System.ComponentModel.DataAnnotations;

namespace StudentHub.Web.Models;

public class Korisnik
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string Ime { get; set; } = "";

    [Required, MaxLength(50)]
    public string Prezime { get; set; } = "";

    [Required, MaxLength(255), EmailAddress]
    public string Email { get; set; } = "";

    [Required, MaxLength(255)]
    public string LozinkaHash { get; set; } = "";

    public UlogaKorisnika Uloga { get; set; } = UlogaKorisnika.Student;

    [MaxLength(500)]
    public string? Biografija { get; set; }

    /// <summary>Javni URL profilne slike (TIM4-6), ili null ako korisnik nema sliku.</summary>
    [MaxLength(500)]
    public string? ProfilnaSlikaUrl { get; set; }

    public DateTime DatumRegistracije { get; set; } = DateTime.UtcNow;

    // --- postavke privatnosti (TIM4-138) ---
    // Zadane vrijednosti moraju ostati jednake onima u KatalogRazinaVidljivosti (to cuva test).

    /// <summary>Tko uopce smije otvoriti profil.</summary>
    public RazinaVidljivosti VidljivostProfila { get; set; } = RazinaVidljivosti.Javno;

    public RazinaVidljivosti VidljivostEmaila { get; set; } = RazinaVidljivosti.SamoPrijavljeni;
    public RazinaVidljivosti VidljivostVjestina { get; set; } = RazinaVidljivosti.Javno;
    public RazinaVidljivosti VidljivostProjekata { get; set; } = RazinaVidljivosti.Javno;

    public string PunoIme => $"{Ime} {Prezime}";

    public ICollection<Projekt> Projekti { get; set; } = new List<Projekt>();
    public ICollection<Feedback> Feedbackovi { get; set; } = new List<Feedback>();
    public ICollection<KorisnikVjestina> Vjestine { get; set; } = new List<KorisnikVjestina>();
    public ICollection<Ponuda> Ponude { get; set; } = new List<Ponuda>();
    public ICollection<ClanTima> Clanstva { get; set; } = new List<ClanTima>();
}
