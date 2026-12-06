using StudentHub.Web.Models;

namespace StudentHub.Web.Services.Projekti.Status;

/// <summary>Stize li iz obrasca vrijednost koja uopce postoji u enumeraciji.</summary>
public class StatusMoraBitiPoznat : IPraviloStatusa
{
    public string? Provjeri(PromjenaStatusa promjena) =>
        Enum.IsDefined(promjena.Novi) ? null : "Nepoznat status projekta.";
}
