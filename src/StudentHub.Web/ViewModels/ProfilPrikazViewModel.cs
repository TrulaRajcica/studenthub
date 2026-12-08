using StudentHub.Web.Services.Profil;
using StudentHub.Web.Services.Vjestine;

namespace StudentHub.Web.ViewModels;

/// <summary>Stranica profila: osobni podaci i vjestine. Skladaju se u kontroleru iz dva odvojena servisa.</summary>
public record ProfilPrikazViewModel(PodaciProfila Profil, SazetakVjestina Vjestine);
