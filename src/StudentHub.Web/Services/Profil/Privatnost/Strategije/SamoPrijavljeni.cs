using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Profil.Privatnost.Strategije;

public class SamoPrijavljeni : IStrategijaVidljivosti
{
    public RazinaVidljivosti Razina => RazinaVidljivosti.SamoPrijavljeni;
    public bool SmijeVidjeti(KontekstGledanja kontekst) => kontekst.JePrijavljen;
}
