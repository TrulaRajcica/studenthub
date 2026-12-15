using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Profil.Privatnost.Strategije;

/// <summary>
/// Sto strategija treba znati o gledatelju. Podatke (je li prijavljen, dijele li projekt) sastavlja servis
/// prije poziva, pa strategije ne diraju bazu i mogu se testirati bez nje.
/// </summary>
public record KontekstGledanja(int VlasnikId, int? GledateljId, bool DijeleProjekt)
{
    public bool JePrijavljen => GledateljId.HasValue;
    public bool JeVlasnik => GledateljId == VlasnikId;
}

/// <summary>
/// Ponasajni obrazac Strategy (TIM4-138): pravilo "tko smije vidjeti" je zasebna klasa po razini.
/// Nova razina = nova klasa + jedan redak u Program.cs; servis se ne mijenja (OCP).
/// </summary>
public interface IStrategijaVidljivosti
{
    /// <summary>Razina koju ova strategija provodi.</summary>
    RazinaVidljivosti Razina { get; }

    bool SmijeVidjeti(KontekstGledanja kontekst);
}
