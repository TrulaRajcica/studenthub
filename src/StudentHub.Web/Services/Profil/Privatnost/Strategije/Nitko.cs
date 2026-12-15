using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Profil.Privatnost.Strategije;

/// <summary>Privatno: nitko osim vlasnika. Vlasnika uvijek propusta servis, ne strategija, da to vrijedi za svaku razinu jednako.</summary>
public class Nitko : IStrategijaVidljivosti
{
    public RazinaVidljivosti Razina => RazinaVidljivosti.Privatno;
    public bool SmijeVidjeti(KontekstGledanja kontekst) => false;
}
