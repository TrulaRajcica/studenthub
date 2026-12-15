using StudentHub.Web.Services.Profil.Privatnost.Prikaz;

namespace StudentHub.Web.ViewModels;

public record PretragaKorisnikaViewModel(string? Upit, IReadOnlyList<IPrikazProfila> Rezultati);
