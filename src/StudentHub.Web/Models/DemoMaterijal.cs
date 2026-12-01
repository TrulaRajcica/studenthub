using System.ComponentModel.DataAnnotations;

namespace StudentHub.Web.Models;

public enum TipMaterijala { Slika, Video, Pdf, Repozitorij }

/// <summary>Demonstracijski materijal projekta: slika, video, PDF ili poveznica na repozitorij (TIM4-143).</summary>
public class DemoMaterijal
{
    public int Id { get; set; }

    public int ProjektId { get; set; }
    public Projekt? Projekt { get; set; }

    public TipMaterijala Tip { get; set; }

    [Required, MaxLength(500)]
    public string Url { get; set; } = "";

    [MaxLength(255)]
    public string? NazivDatoteke { get; set; }

    public int Redoslijed { get; set; }
}
