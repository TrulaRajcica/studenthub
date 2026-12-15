using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Profil.Privatnost.Strategije;

/// <summary>Suradnici su korisnici koji dijele barem jedan projekt (kao vlasnik i clan tima ili kao clanovi istog tima).</summary>
public class SamoSuradnici : IStrategijaVidljivosti
{
    public RazinaVidljivosti Razina => RazinaVidljivosti.SamoSuradnici;
    public bool SmijeVidjeti(KontekstGledanja kontekst) => kontekst.JePrijavljen && kontekst.DijeleProjekt;
}
