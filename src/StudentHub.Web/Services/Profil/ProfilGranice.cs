namespace StudentHub.Web.Services.Profil;

/// <summary>
/// Ogranicenja duljine polja profila na jednom mjestu. Koriste ih i obrazac (atributi validacije)
/// i servis, pa se granica ne moze razlikovati izmedu dva sloja. Vrijednosti prate Korisnik.cs.
/// </summary>
public static class ProfilGranice
{
    public const int Ime = 50;
    public const int Prezime = 50;
    public const int Biografija = 500;
}
