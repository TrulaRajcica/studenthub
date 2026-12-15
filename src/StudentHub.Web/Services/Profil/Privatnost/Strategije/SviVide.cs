using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Profil.Privatnost.Strategije;

public class SviVide : IStrategijaVidljivosti
{
    public RazinaVidljivosti Razina => RazinaVidljivosti.Javno;
    public bool SmijeVidjeti(KontekstGledanja kontekst) => true;
}
