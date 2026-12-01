using System.ComponentModel.DataAnnotations;

namespace StudentHub.Web.Models;

/// <summary>Sifrarnik tehnologija koje projekt koristi (TIM4-143).</summary>
public class Tehnologija
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string Naziv { get; set; } = "";

    public ICollection<ProjektTehnologija> Projekti { get; set; } = new List<ProjektTehnologija>();
}

public class ProjektTehnologija
{
    public int ProjektId { get; set; }
    public Projekt? Projekt { get; set; }

    public int TehnologijaId { get; set; }
    public Tehnologija? Tehnologija { get; set; }
}
