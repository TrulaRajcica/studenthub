using System.ComponentModel.DataAnnotations;

namespace StudentHub.Web.Models;

/// <summary>
/// Jedna poveznica za obnovu lozinke (TIM4-188). Sam token se nikad ne sprema, samo njegov SHA-256
/// sazetak, pa curenje baze ne otkriva valjane poveznice. Poveznica vrijedi do DatumIsteka i
/// moze se iskoristiti samo jednom (DatumKoristenja je tada postavljen).
/// </summary>
public class ZahtjevZaObnovuLozinke
{
    public int Id { get; set; }

    public int KorisnikId { get; set; }
    public Korisnik? Korisnik { get; set; }

    [Required, MaxLength(64)]
    public string TokenHash { get; set; } = "";

    public DateTime DatumKreiranja { get; set; }
    public DateTime DatumIsteka { get; set; }
    public DateTime? DatumKoristenja { get; set; }
}
