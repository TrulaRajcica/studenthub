using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Projekti.Status;

/// <summary>
/// Arhiva je zavrsno stanje: arhivirani projekt se ne vraca u izradu, da povijest
/// na platformi ostane tocna. Ako autor nastavlja rad, otvara novi projekt.
/// </summary>
public class ArhiviranSeNeVracaUIzradu : IPraviloStatusa
{
    public string? Provjeri(PromjenaStatusa promjena) =>
        promjena.Projekt.Status == StatusProjekta.Arhiviran && promjena.Novi == StatusProjekta.UIzradi
            ? "Arhivirani projekt se ne može vratiti u izradu."
            : null;
}
